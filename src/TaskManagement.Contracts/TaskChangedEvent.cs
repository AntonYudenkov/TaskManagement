namespace TaskManagement.Contracts;

/// <summary>
/// Событие изменения задачи. Передаётся синхронно (HTTP) и асинхронно (Kafka).
/// </summary>
/// <remarks>
/// Событие содержит полный снимок задачи на момент изменения, поэтому получателю
/// не нужно обращаться в API за актуальными данными.
/// Статус передаётся строкой, чтобы контракт не зависел от доменной модели.
/// </remarks>
public sealed record TaskChangedEvent
{
    /// <summary>Уникальный идентификатор события (для идемпотентной обработки).</summary>
    public required Guid EventId { get; init; }

    /// <summary>Тип события.</summary>
    public required TaskEventType EventType { get; init; }

    /// <summary>Идентификатор задачи.</summary>
    public required Guid TaskId { get; init; }

    /// <summary>Название задачи.</summary>
    public required string Title { get; init; }

    /// <summary>Описание задачи.</summary>
    public string? Description { get; init; }

    /// <summary>Статус задачи (New, InProgress, Completed).</summary>
    public required string Status { get; init; }

    /// <summary>Дата создания задачи (UTC).</summary>
    public required DateTime CreatedAt { get; init; }

    /// <summary>Дата последнего изменения задачи (UTC).</summary>
    public required DateTime UpdatedAt { get; init; }

    /// <summary>Момент, когда произошло событие (UTC).</summary>
    public required DateTime OccurredAt { get; init; }
}
