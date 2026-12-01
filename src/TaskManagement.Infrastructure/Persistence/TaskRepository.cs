using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Abstractions;
using TaskManagement.Domain;

namespace TaskManagement.Infrastructure.Persistence;

/// <summary>
/// Хранилище задач на EF Core.
/// </summary>
public sealed class TaskRepository : ITaskRepository
{
    private readonly TaskDbContext _dbContext;

    /// <summary>
    /// Создаёт хранилище.
    /// </summary>
    /// <param name="dbContext">Контекст EF Core.</param>
    public TaskRepository(TaskDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TaskItem>> GetAllAsync(TaskItemStatus? status, CancellationToken cancellationToken)
    {
        var query = _dbContext.Tasks.AsNoTracking();

        if (status is { } statusFilter)
        {
            query = query.Where(task => task.Status == statusFilter);
        }

        return await query
            .OrderByDescending(task => task.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _dbContext.Tasks.FirstOrDefaultAsync(task => task.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task AddAsync(TaskItem task, CancellationToken cancellationToken) =>
        await _dbContext.Tasks.AddAsync(task, cancellationToken);

    /// <inheritdoc />
    public void Remove(TaskItem task) => _dbContext.Tasks.Remove(task);

    /// <inheritdoc />
    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
