using TaskManagement.Contracts;

namespace TaskManagement.Application.Abstractions;

/// <summary>
/// Один канал доставки событий (например, HTTP-вызов сервиса-слушателя или Kafka).
/// </summary>
/// <remarks>
/// Новый канал добавляется регистрацией ещё одной реализации в DI,
/// без изменения существующего кода (принцип открытости/закрытости).
/// </remarks>
public interface ITaskEventSink
{
    /// <summary>Название канала для логов.</summary>
    string Name { get; }

    /// <summary>
    /// Отправляет событие в канал.
    /// </summary>
    /// <param name="taskEvent">Событие изменения задачи.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    Task SendAsync(TaskChangedEvent taskEvent, CancellationToken cancellationToken);
}
