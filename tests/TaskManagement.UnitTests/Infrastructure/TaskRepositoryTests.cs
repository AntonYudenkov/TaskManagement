using Microsoft.EntityFrameworkCore;
using TaskManagement.Domain;
using TaskManagement.Infrastructure.Persistence;

namespace TaskManagement.UnitTests.Infrastructure;

public sealed class TaskRepositoryTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private readonly TaskDbContext _dbContext;
    private readonly TaskRepository _repository;

    public TaskRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<TaskDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _dbContext = new TaskDbContext(options);
        _repository = new TaskRepository(_dbContext);
    }

    [Fact]
    public async Task AddAndGetById_ReturnsSavedTask()
    {
        var task = TaskItem.Create("Задача", "описание", Now);

        await _repository.AddAsync(task, CancellationToken.None);
        await _repository.SaveChangesAsync(CancellationToken.None);

        var loaded = await _repository.GetByIdAsync(task.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal("Задача", loaded.Title);
    }

    [Fact]
    public async Task GetAllAsync_FiltersByStatus_AndSortsNewestFirst()
    {
        var oldNew = TaskItem.Create("Старая новая", null, Now);
        var inProgress = TaskItem.Create("В работе", null, Now.AddMinutes(1));
        inProgress.ChangeStatus(TaskItemStatus.InProgress, Now.AddMinutes(1));
        var freshNew = TaskItem.Create("Свежая новая", null, Now.AddMinutes(2));

        foreach (var task in new[] { oldNew, inProgress, freshNew })
        {
            await _repository.AddAsync(task, CancellationToken.None);
        }

        await _repository.SaveChangesAsync(CancellationToken.None);

        var onlyNew = await _repository.GetAllAsync(TaskItemStatus.New, CancellationToken.None);
        var all = await _repository.GetAllAsync(null, CancellationToken.None);

        Assert.Equal(new[] { "Свежая новая", "Старая новая" }, onlyNew.Select(t => t.Title));
        Assert.Equal(3, all.Count);
    }

    [Fact]
    public async Task Remove_DeletesTask()
    {
        var task = TaskItem.Create("Задача", null, Now);
        await _repository.AddAsync(task, CancellationToken.None);
        await _repository.SaveChangesAsync(CancellationToken.None);

        _repository.Remove(task);
        await _repository.SaveChangesAsync(CancellationToken.None);

        Assert.Null(await _repository.GetByIdAsync(task.Id, CancellationToken.None));
    }

    public void Dispose() => _dbContext.Dispose();
}
