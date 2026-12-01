using TaskManagement.Domain;

namespace TaskManagement.Application.Abstractions;

/// <summary>
/// Хранилище задач. Реализация находится в слое инфраструктуры (EF Core).
/// </summary>
public interface ITaskRepository
{
    /// <summary>
    /// Возвращает задачи, отсортированные от новых к старым.
    /// </summary>
    /// <param name="status">Фильтр по статусу; <c>null</c> — все задачи.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Список задач (только для чтения, без отслеживания изменений).</returns>
    Task<IReadOnlyList<TaskItem>> GetAllAsync(TaskItemStatus? status, CancellationToken cancellationToken);

    /// <summary>
    /// Ищет задачу по идентификатору. Найденная задача отслеживается,
    /// поэтому её изменения сохранятся при вызове <see cref="SaveChangesAsync"/>.
    /// </summary>
    /// <param name="id">Идентификатор задачи.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Задача или <c>null</c>, если не найдена.</returns>
    Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Добавляет новую задачу (сохраняется при вызове <see cref="SaveChangesAsync"/>).
    /// </summary>
    /// <param name="task">Задача.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    Task AddAsync(TaskItem task, CancellationToken cancellationToken);

    /// <summary>
    /// Помечает задачу на удаление (удаляется при вызове <see cref="SaveChangesAsync"/>).
    /// </summary>
    /// <param name="task">Задача.</param>
    void Remove(TaskItem task);

    /// <summary>
    /// Сохраняет все накопленные изменения в базе данных.
    /// </summary>
    /// <param name="cancellationToken">Токен отмены.</param>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
