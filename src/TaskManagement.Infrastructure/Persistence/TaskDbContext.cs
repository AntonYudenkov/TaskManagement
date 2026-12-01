using Microsoft.EntityFrameworkCore;
using TaskManagement.Domain;

namespace TaskManagement.Infrastructure.Persistence;

/// <summary>
/// Контекст EF Core для базы задач.
/// </summary>
public sealed class TaskDbContext : DbContext
{
    /// <summary>
    /// Создаёт контекст.
    /// </summary>
    /// <param name="options">Настройки контекста.</param>
    public TaskDbContext(DbContextOptions<TaskDbContext> options) : base(options)
    {
    }

    /// <summary>Задачи.</summary>
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TaskDbContext).Assembly);
    }
}
