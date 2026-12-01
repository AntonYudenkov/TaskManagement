using System.Diagnostics;
using System.Text;
using Confluent.Kafka;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenTelemetry;
using OpenTelemetry.Context.Propagation;
using TaskManagement.Application.Abstractions;
using TaskManagement.Contracts;

namespace TaskManagement.Infrastructure.Messaging.Kafka;

/// <summary>
/// Асинхронная доставка событий: публикация в топик Kafka (producer).
/// </summary>
/// <remarks>
/// Ключ сообщения — идентификатор задачи, поэтому все события одной задачи
/// попадают в одну партицию и читаются в порядке отправки.
/// Контекст трассировки передаётся в заголовках сообщения (W3C traceparent).
/// </remarks>
public sealed class KafkaTaskEventSink : ITaskEventSink
{
    private readonly IProducer<string, string> _producer;
    private readonly KafkaProducerOptions _options;
    private readonly ILogger<KafkaTaskEventSink> _logger;

    /// <summary>
    /// Создаёт канал доставки.
    /// </summary>
    /// <param name="producer">Продюсер Kafka (singleton).</param>
    /// <param name="options">Настройки Kafka.</param>
    /// <param name="logger">Логгер.</param>
    public KafkaTaskEventSink(
        IProducer<string, string> producer,
        IOptions<KafkaProducerOptions> options,
        ILogger<KafkaTaskEventSink> logger)
    {
        _producer = producer;
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => "kafka";

    /// <inheritdoc />
    public async Task SendAsync(TaskChangedEvent taskEvent, CancellationToken cancellationToken)
    {
        var topic = _options.Topic;

        using var activity = TaskEventsTelemetry.ActivitySource.StartActivity($"{topic} publish", ActivityKind.Producer);
        activity?.SetTag("messaging.system", "kafka");
        activity?.SetTag("messaging.destination.name", topic);
        activity?.SetTag("task.id", taskEvent.TaskId);
        activity?.SetTag("task.event_type", taskEvent.EventType.ToString());

        var headers = new Headers
        {
            { "event-type", Encoding.UTF8.GetBytes(taskEvent.EventType.ToString()) }
        };

        var contextToInject = activity?.Context ?? Activity.Current?.Context ?? default;
        Propagators.DefaultTextMapPropagator.Inject(
            new PropagationContext(contextToInject, Baggage.Current),
            headers,
            static (carrier, key, value) => carrier.Add(key, Encoding.UTF8.GetBytes(value)));

        var message = new Message<string, string>
        {
            Key = taskEvent.TaskId.ToString(),
            Value = TaskEventSerializer.Serialize(taskEvent),
            Headers = headers
        };

        var result = await _producer.ProduceAsync(topic, message, cancellationToken);

        activity?.SetTag("messaging.kafka.destination.partition", result.Partition.Value);
        activity?.SetTag("messaging.kafka.message.offset", result.Offset.Value);

        _logger.LogInformation(
            "Событие {EventType} по задаче {TaskId} отправлено в Kafka: {Topic}[{Partition}]@{Offset}",
            taskEvent.EventType,
            taskEvent.TaskId,
            result.Topic,
            result.Partition.Value,
            result.Offset.Value);
    }
}
