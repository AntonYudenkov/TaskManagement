using Microsoft.Extensions.Logging;
using TaskManagement.Application.Abstractions;
using TaskManagement.Contracts;
using TaskManagement.Domain;

namespace TaskManagement.Application.Tasks;

/// <summary>
/// Реализация сценариев работы с задачами.
/// </summary>
/// <remarks>
/// Порядок операций: изменение сохраняется в БД, затем публикуется событие.
/// Публикация идёт с <see cref="CancellationToken.None"/>: если клиент оборвал запрос
/// после сохранения, событие всё равно должно уйти.
/// </remarks>
public sealed class TaskService : ITaskService
{
    private readonly ITaskRepository _repository;
    private readonly ITaskEventPublisher _publisher;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<TaskService> _logger;

    /// <summary>
    /// Создаёт сервис задач.
    /// </summary>
    /// <param name="repository">Хранилище задач.</param>
    /// <param name="publisher">Публикатор событий.</param>
    /// <param name="timeProvider">Источник текущего времени (подменяется в тестах).</param>
    /// <param name="logger">Логгер.</param>
    public TaskService(
        ITaskRepository repository,
        ITaskEventPublisher publisher,
        TimeProvider timeProvider,
        ILogger<TaskService> logger)
    {
        _repository = repository;
        _publisher = publisher;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    /// <inheritdoc />
    public async Task<IReadOnlyList<TaskDto>> GetAllAsync(TaskItemStatus? status, CancellationToken cancellationToken)
    {
        var tasks = await _repository.GetAllAsync(status, cancellationToken);
        return tasks.Select(task => task.ToDto()).ToList();
    }

    /// <inheritdoc />
    public async Task<TaskDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var task = await _repository.GetByIdAsync(id, cancellationToken);
        return task?.ToDto();
    }

    /// <inheritdoc />
    public async Task<TaskDto> CreateAsync(CreateTaskRequest request, CancellationToken cancellationToken)
    {
        var now = UtcNow;
        var task = TaskItem.Create(request.Title, request.Description, now);

        await _repository.AddAsync(task, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Создана задача {TaskId} \"{Title}\"", task.Id, task.Title);

        await _publisher.PublishAsync(task.ToEvent(TaskEventType.Created, now), CancellationToken.None);
        return task.ToDto();
    }

    /// <inheritdoc />
    public async Task<TaskDto?> UpdateAsync(Guid id, UpdateTaskRequest request, CancellationToken cancellationToken)
    {
        var task = await _repository.GetByIdAsync(id, cancellationToken);
        if (task is null)
        {
            _logger.LogInformation("Задача {TaskId} для обновления не найдена", id);
            return null;
        }

        var now = UtcNow;
        task.Update(request.Title, request.Description, RequireStatus(request.Status), now);
        await _repository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Обновлена задача {TaskId}, статус {Status}", task.Id, task.Status);

        await _publisher.PublishAsync(task.ToEvent(TaskEventType.Updated, now), CancellationToken.None);
        return task.ToDto();
    }

    /// <inheritdoc />
    public async Task<TaskDto?> ChangeStatusAsync(Guid id, ChangeTaskStatusRequest request, CancellationToken cancellationToken)
    {
        var task = await _repository.GetByIdAsync(id, cancellationToken);
        if (task is null)
        {
            _logger.LogInformation("Задача {TaskId} для смены статуса не найдена", id);
            return null;
        }

        var now = UtcNow;
        task.ChangeStatus(RequireStatus(request.Status), now);
        await _repository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Статус задачи {TaskId} изменён на {Status}", task.Id, task.Status);

        await _publisher.PublishAsync(task.ToEvent(TaskEventType.Updated, now), CancellationToken.None);
        return task.ToDto();
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var task = await _repository.GetByIdAsync(id, cancellationToken);
        if (task is null)
        {
            _logger.LogInformation("Задача {TaskId} для удаления не найдена", id);
            return false;
        }

        _repository.Remove(task);
        await _repository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Удалена задача {TaskId}", task.Id);

        await _publisher.PublishAsync(task.ToEvent(TaskEventType.Deleted, UtcNow), CancellationToken.None);
        return true;
    }

    private static TaskItemStatus RequireStatus(TaskItemStatus? status) =>
        status ?? throw new DomainValidationException("Не указан статус задачи.");
}
