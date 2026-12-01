using TaskManagement.Contracts;
using TaskManagement.Domain;

namespace TaskManagement.Application.Tasks;

/// <summary>
/// Преобразования доменной модели в DTO и события.
/// </summary>
public static class TaskMappings
{
    /// <summary>
    /// Преобразует задачу в DTO для ответа API.
    /// </summary>
    /// <param name="task">Задача.</param>
    /// <returns>DTO задачи.</returns>
    public static TaskDto ToDto(this TaskItem task) =>
        new(task.Id, task.Title, task.Description, task.Status, task.CreatedAt, task.UpdatedAt);

    /// <summary>
    /// Создаёт событие изменения задачи со снимком её текущего состояния.
    /// </summary>
    /// <param name="task">Задача.</param>
    /// <param name="eventType">Тип события.</param>
    /// <param name="occurredAt">Время события (UTC).</param>
    /// <returns>Событие.</returns>
    public static TaskChangedEvent ToEvent(this TaskItem task, TaskEventType eventType, DateTime occurredAt) =>
        new()
        {
            EventId = Guid.NewGuid(),
            EventType = eventType,
            TaskId = task.Id,
            Title = task.Title,
            Description = task.Description,
            Status = task.Status.ToString(),
            CreatedAt = task.CreatedAt,
            UpdatedAt = task.UpdatedAt,
            OccurredAt = occurredAt
        };
}
