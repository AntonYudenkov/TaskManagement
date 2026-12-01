namespace TaskManagement.Infrastructure.Messaging.Http;

/// <summary>
/// Настройки синхронной доставки событий в сервис-слушатель (секция <c>EventListener</c>).
/// </summary>
public sealed class EventListenerOptions
{
    /// <summary>Имя секции конфигурации.</summary>
    public const string SectionName = "EventListener";

    /// <summary>Включена ли синхронная доставка.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Базовый адрес сервиса-слушателя, например <c>http://localhost:5001</c>.</summary>
    public string BaseUrl { get; set; } = "http://localhost:5001";

    /// <summary>Таймаут HTTP-запроса в секундах.</summary>
    public int TimeoutSeconds { get; set; } = 5;
}
