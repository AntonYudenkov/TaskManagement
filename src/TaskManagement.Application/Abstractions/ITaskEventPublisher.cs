using TaskManagement.Contracts;

namespace TaskManagement.Application.Abstractions;

/// <summary>
/// Публикует события изменения задач. Бизнес-логика зависит только от этой абстракции
/// и не знает, куда именно уходят события (HTTP, Kafka и т.д.).
/// </summary>
public interface ITaskEventPublisher
{
    /// <summary>
    /// Публикует событие.
    /// </summary>
    /// <param name="taskEvent">Событие изменения задачи.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    Task PublishAsync(TaskChangedEvent taskEvent, CancellationToken cancellationToken);
}
