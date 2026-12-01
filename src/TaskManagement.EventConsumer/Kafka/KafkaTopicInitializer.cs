using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Microsoft.Extensions.Options;

namespace TaskManagement.EventConsumer.Kafka;

/// <summary>
/// Создаёт топик событий при старте, если его ещё нет.
/// Ждёт, пока брокер станет доступен (актуально при запуске через docker compose).
/// </summary>
public sealed class KafkaTopicInitializer
{
    private readonly KafkaConsumerOptions _options;
    private readonly ILogger<KafkaTopicInitializer> _logger;

    /// <summary>
    /// Создаёт инициализатор.
    /// </summary>
    /// <param name="options">Настройки Kafka.</param>
    /// <param name="logger">Логгер.</param>
    public KafkaTopicInitializer(IOptions<KafkaConsumerOptions> options, ILogger<KafkaTopicInitializer> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Гарантирует, что топик существует.
    /// </summary>
    /// <param name="cancellationToken">Токен отмены.</param>
    public async Task EnsureTopicExistsAsync(CancellationToken cancellationToken)
    {
        using var admin = new AdminClientBuilder(new AdminClientConfig { BootstrapServers = _options.BootstrapServers }).Build();

        var topic = new TopicSpecification
        {
            Name = _options.Topic,
            NumPartitions = _options.TopicPartitions,
            ReplicationFactor = 1
        };

        var createOptions = new CreateTopicsOptions { RequestTimeout = TimeSpan.FromSeconds(10) };

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await admin.CreateTopicsAsync(new[] { topic }, createOptions);
                _logger.LogInformation("Топик {Topic} создан ({Partitions} партиции)", topic.Name, topic.NumPartitions);
                return;
            }
            catch (CreateTopicsException ex) when (ex.Results.All(r => r.Error.Code == ErrorCode.TopicAlreadyExists))
            {
                _logger.LogInformation("Топик {Topic} уже существует", topic.Name);
                return;
            }
            catch (KafkaException ex)
            {
                _logger.LogWarning(
                    "Kafka недоступна ({Reason}), повтор через {Delay} с",
                    ex.Error.Reason,
                    _options.RetryDelaySeconds);

                await Task.Delay(TimeSpan.FromSeconds(_options.RetryDelaySeconds), cancellationToken);
            }
        }
    }
}
