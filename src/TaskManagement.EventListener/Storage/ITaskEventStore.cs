namespace TaskManagement.EventListener.Storage;

/// <summary>
/// Хранилище полученных событий для просмотра через API.
/// </summary>
public interface ITaskEventStore
{
    /// <summary>
    /// Сохраняет событие. Повторно присланное событие (с тем же EventId) игнорируется.
    /// </summary>
    /// <param name="receivedEvent">Полученное событие.</param>
    /// <returns><c>true</c>, если событие новое; <c>false</c>, если это дубликат.</returns>
    bool TryAdd(ReceivedTaskEvent receivedEvent);

    /// <summary>
    /// Возвращает последние события, от новых к старым.
    /// </summary>
    /// <param name="taskId">Фильтр по задаче; <c>null</c> — все задачи.</param>
    /// <param name="take">Максимальное количество событий.</param>
    /// <returns>События.</returns>
    IReadOnlyList<ReceivedTaskEvent> GetLatest(Guid? taskId, int take);

    /// <summary>
    /// Ищет событие по идентификатору.
    /// </summary>
    /// <param name="eventId">Идентификатор события.</param>
    /// <returns>Событие или <c>null</c>.</returns>
    ReceivedTaskEvent? FindByEventId(Guid eventId);
}
