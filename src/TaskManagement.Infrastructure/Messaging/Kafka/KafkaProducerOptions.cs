namespace TaskManagement.Infrastructure.Messaging.Kafka;

/// <summary>
/// Настройки отправки событий в Kafka (секция <c>Kafka</c>).
/// </summary>
public sealed class KafkaProducerOptions
{
    /// <summary>Имя секции конфигурации.</summary>
    public const string SectionName = "Kafka";

    /// <summary>Включена ли отправка в Kafka.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Адреса брокеров, например <c>localhost:9092</c>.</summary>
    public string BootstrapServers { get; set; } = "localhost:9092";

    /// <summary>Топик для событий задач.</summary>
    public string Topic { get; set; } = "task-events";

    /// <summary>Идентификатор клиента-продюсера.</summary>
    public string ClientId { get; set; } = "task-management-api";

    /// <summary>
    /// Сколько миллисекунд продюсер пытается доставить сообщение, прежде чем вернуть ошибку.
    /// </summary>
    public int MessageTimeoutMs { get; set; } = 10_000;
}
