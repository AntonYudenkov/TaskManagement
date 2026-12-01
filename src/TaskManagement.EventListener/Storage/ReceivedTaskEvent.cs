using TaskManagement.Contracts;

namespace TaskManagement.EventListener.Storage;

/// <summary>
/// Событие, полученное сервисом-слушателем.
/// </summary>
/// <param name="Event">Само событие.</param>
/// <param name="ReceivedAt">Когда событие получено (UTC).</param>
public sealed record ReceivedTaskEvent(TaskChangedEvent Event, DateTime ReceivedAt);
