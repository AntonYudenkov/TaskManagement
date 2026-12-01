using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using Microsoft.Extensions.Options;
using OpenTelemetry;
using OpenTelemetry.Context.Propagation;
using TaskManagement.Contracts;
using TaskManagement.EventConsumer.Handling;

namespace TaskManagement.EventConsumer.Kafka;

/// <summary>
/// Фоновый сервис-потребитель (consumer): читает события задач из Kafka и передаёт их обработчику.
/// </summary>
/// <remarks>
/// Смещение сохраняется только после обработки сообщения (at-least-once).
/// Сообщения, которые невозможно разобрать, логируются и пропускаются, чтобы не блокировать партицию.
/// </remarks>
public sealed class TaskEventsConsumerService : BackgroundService
{
    private readonly KafkaConsumerOptions _options;
    private readonly KafkaTopicInitializer _topicInitializer;
    private readonly ITaskEventHandler _handler;
    private readonly ILogger<TaskEventsConsumerService> _logger;

    /// <summary>
    /// Создаёт сервис-потребитель.
    /// </summary>
    /// <param name="options">Настройки Kafka.</param>
    /// <param name="topicInitializer">Инициализатор топика.</param>
    /// <param name="handler">Обработчик событий.</param>
    /// <param name="logger">Логгер.</param>
    public TaskEventsConsumerService(
        IOptions<KafkaConsumerOptions> options,
        KafkaTopicInitializer topicInitializer,
        ITaskEventHandler handler,
        ILogger<TaskEventsConsumerService> logger)
    {
        _options = options.Value;
        _topicInitializer = topicInitializer;
        _handler = handler;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        // Consume() блокирует поток, поэтому цикл чтения уходит в отдельную задачу
        // и не задерживает запуск хоста.
        Task.Run(() => ConsumeLoopAsync(stoppingToken), stoppingToken);

    private async Task ConsumeLoopAsync(CancellationToken stoppingToken)
    {
        if (_options.CreateTopicIfMissing)
        {
            await _topicInitializer.EnsureTopicExistsAsync(stoppingToken);
        }

        var config = new ConsumerConfig
        {
            BootstrapServers = _options.BootstrapServers,
            GroupId = _options.GroupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = true,
            EnableAutoOffsetStore = false
        };

        using var consumer = new ConsumerBuilder<string, string>(config)
            .SetErrorHandler((_, error) => _logger.LogWarning("Ошибка Kafka: {Reason}", error.Reason))
            .SetPartitionsAssignedHandler((_, partitions) =>
                _logger.LogInformation("Назначены партиции: {Partitions}", string.Join(", ", partitions)))
            .Build();

        consumer.Subscribe(_options.Topic);
        _logger.LogInformation("Подписка на топик {Topic}, группа {GroupId}", _options.Topic, _options.GroupId);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<string, string>? result;
                try
                {
                    result = consumer.Consume(stoppingToken);
                }
                catch (ConsumeException ex)
                {
                    _logger.LogError(ex, "Не удалось прочитать сообщение из Kafka: {Reason}", ex.Error.Reason);
                    continue;
                }

                if (result?.Message is null)
                {
                    continue;
                }

                await ProcessAsync(result, stoppingToken);
                consumer.StoreOffset(result);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Штатная остановка сервиса.
        }
        finally
        {
            consumer.Close();
            _logger.LogInformation("Потребитель Kafka остановлен");
        }
    }

    private async Task ProcessAsync(ConsumeResult<string, string> result, CancellationToken cancellationToken)
    {
        var parentContext = Propagators.DefaultTextMapPropagator.Extract(
            default,
            result.Message.Headers,
            static (headers, key) => headers is not null && headers.TryGetLastBytes(key, out var value)
                ? new[] { Encoding.UTF8.GetString(value) }
                : Array.Empty<string>());

        Baggage.Current = parentContext.Baggage;

        using var activity = TaskEventsTelemetry.ActivitySource.StartActivity(
            $"{result.Topic} process",
            ActivityKind.Consumer,
            parentContext.ActivityContext);

        activity?.SetTag("messaging.system", "kafka");
        activity?.SetTag("messaging.destination.name", result.Topic);
        activity?.SetTag("messaging.kafka.destination.partition", result.Partition.Value);
        activity?.SetTag("messaging.kafka.message.offset", result.Offset.Value);

        var metadata = new KafkaMessageMetadata(result.Topic, result.Partition.Value, result.Offset.Value);

        TaskChangedEvent taskEvent;
        try
        {
            taskEvent = TaskEventSerializer.Deserialize(result.Message.Value);
        }
        catch (JsonException ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, "Invalid message");
            _logger.LogError(ex, "Некорректное сообщение в {Metadata}, пропущено: {Value}", metadata, result.Message.Value);
            return;
        }

        try
        {
            await _handler.HandleAsync(taskEvent, metadata, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            _logger.LogError(ex, "Ошибка обработки события {EventId} из {Metadata}", taskEvent.EventId, metadata);
        }
    }
}
