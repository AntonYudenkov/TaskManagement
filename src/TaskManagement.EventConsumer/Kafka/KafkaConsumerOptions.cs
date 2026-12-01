namespace TaskManagement.EventConsumer.Kafka;

/// <summary>
/// Настройки чтения событий из Kafka (секция <c>Kafka</c>).
/// </summary>
public sealed class KafkaConsumerOptions
{
    /// <summary>Имя секции конфигурации.</summary>
    public const string SectionName = "Kafka";

    /// <summary>Адреса брокеров, например <c>localhost:9092</c>.</summary>
    public string BootstrapServers { get; set; } = "localhost:9092";

    /// <summary>Топик с событиями задач.</summary>
    public string Topic { get; set; } = "task-events";

    /// <summary>Группа потребителей.</summary>
    public string GroupId { get; set; } = "task-events-logger";

    /// <summary>Создавать ли топик при старте, если его нет.</summary>
    public bool CreateTopicIfMissing { get; set; } = true;

    /// <summary>Количество партиций при создании топика.</summary>
    public int TopicPartitions { get; set; } = 3;

    /// <summary>Пауза между попытками подключения к Kafka, в секундах.</summary>
    public int RetryDelaySeconds { get; set; } = 5;
}
