namespace TaskManagement.EventListener.Storage;

/// <summary>
/// Настройки хранилища полученных событий (секция <c>EventStore</c>).
/// </summary>
public sealed class EventStoreOptions
{
    /// <summary>Имя секции конфигурации.</summary>
    public const string SectionName = "EventStore";

    /// <summary>Сколько последних событий хранить в памяти.</summary>
    public int Capacity { get; set; } = 1000;
}
