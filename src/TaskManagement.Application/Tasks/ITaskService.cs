using TaskManagement.Domain;

namespace TaskManagement.Application.Tasks;

/// <summary>
/// Сценарии работы с задачами (use cases).
/// </summary>
public interface ITaskService
{
    /// <summary>
    /// Возвращает список задач.
    /// </summary>
    /// <param name="status">Фильтр по статусу; <c>null</c> — все задачи.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Задачи от новых к старым.</returns>
    Task<IReadOnlyList<TaskDto>> GetAllAsync(TaskItemStatus? status, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает задачу по идентификатору.
    /// </summary>
    /// <param name="id">Идентификатор задачи.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Задача или <c>null</c>, если не найдена.</returns>
    Task<TaskDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Создаёт задачу и публикует событие <see cref="Contracts.TaskEventType.Created"/>.
    /// </summary>
    /// <param name="request">Данные новой задачи.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Созданная задача.</returns>
    Task<TaskDto> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Обновляет задачу и публикует событие <see cref="Contracts.TaskEventType.Updated"/>.
    /// </summary>
    /// <param name="id">Идентификатор задачи.</param>
    /// <param name="request">Новые данные задачи.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Обновлённая задача или <c>null</c>, если не найдена.</returns>
    Task<TaskDto?> UpdateAsync(Guid id, UpdateTaskRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Меняет статус задачи и публикует событие <see cref="Contracts.TaskEventType.Updated"/>.
    /// </summary>
    /// <param name="id">Идентификатор задачи.</param>
    /// <param name="request">Новый статус.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Обновлённая задача или <c>null</c>, если не найдена.</returns>
    Task<TaskDto?> ChangeStatusAsync(Guid id, ChangeTaskStatusRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Удаляет задачу и публикует событие <see cref="Contracts.TaskEventType.Deleted"/>.
    /// </summary>
    /// <param name="id">Идентификатор задачи.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns><c>true</c>, если задача удалена; <c>false</c>, если не найдена.</returns>
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
