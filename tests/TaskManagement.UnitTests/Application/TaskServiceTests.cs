using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Tasks;
using TaskManagement.Contracts;
using TaskManagement.Domain;

namespace TaskManagement.UnitTests.Application;

public sealed class TaskServiceTests
{
    private static readonly DateTimeOffset StartTime = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly ITaskRepository _repository = Substitute.For<ITaskRepository>();
    private readonly ITaskEventPublisher _publisher = Substitute.For<ITaskEventPublisher>();
    private readonly FakeTimeProvider _time = new(StartTime);
    private readonly TaskService _service;

    public TaskServiceTests()
    {
        _service = new TaskService(_repository, _publisher, _time, NullLogger<TaskService>.Instance);
    }

    [Fact]
    public async Task CreateAsync_SavesTaskAndPublishesCreatedEvent()
    {
        var request = new CreateTaskRequest { Title = "Отчёт", Description = "Квартальный" };

        var result = await _service.CreateAsync(request, CancellationToken.None);

        Assert.Equal("Отчёт", result.Title);
        Assert.Equal(TaskItemStatus.New, result.Status);
        Assert.Equal(StartTime.UtcDateTime, result.CreatedAt);

        await _repository.Received(1).AddAsync(Arg.Is<TaskItem>(t => t.Id == result.Id), Arg.Any<CancellationToken>());
        await _repository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _publisher.Received(1).PublishAsync(
            Arg.Is<TaskChangedEvent>(e =>
                e.EventType == TaskEventType.Created &&
                e.TaskId == result.Id &&
                e.Status == nameof(TaskItemStatus.New)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_EventIsPublishedAfterSave()
    {
        var calls = new List<string>();
        _repository.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask)
            .AndDoes(_ => calls.Add("save"));
        _publisher.PublishAsync(Arg.Any<TaskChangedEvent>(), Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask)
            .AndDoes(_ => calls.Add("publish"));

        await _service.CreateAsync(new CreateTaskRequest { Title = "Задача" }, CancellationToken.None);

        Assert.Equal(new[] { "save", "publish" }, calls);
    }

    [Fact]
    public async Task UpdateAsync_TaskNotFound_ReturnsNullAndDoesNotPublish()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<TaskItem?>(null));

        var result = await _service.UpdateAsync(
            Guid.NewGuid(),
            new UpdateTaskRequest { Title = "x", Status = TaskItemStatus.InProgress },
            CancellationToken.None);

        Assert.Null(result);
        await _repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        await _publisher.DidNotReceive().PublishAsync(Arg.Any<TaskChangedEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_UpdatesTaskAndPublishesUpdatedEvent()
    {
        var task = TaskItem.Create("Старое", null, StartTime.UtcDateTime);
        _repository.GetByIdAsync(task.Id, Arg.Any<CancellationToken>()).Returns(Task.FromResult<TaskItem?>(task));
        _time.Advance(TimeSpan.FromHours(2));

        var result = await _service.UpdateAsync(
            task.Id,
            new UpdateTaskRequest { Title = "Новое", Description = "описание", Status = TaskItemStatus.InProgress },
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Новое", result.Title);
        Assert.Equal(TaskItemStatus.InProgress, result.Status);
        Assert.Equal(StartTime.UtcDateTime, result.CreatedAt);
        Assert.Equal(StartTime.UtcDateTime.AddHours(2), result.UpdatedAt);

        await _repository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _publisher.Received(1).PublishAsync(
            Arg.Is<TaskChangedEvent>(e => e.EventType == TaskEventType.Updated && e.Title == "Новое"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_MissingStatus_ThrowsValidationError()
    {
        var task = TaskItem.Create("Задача", null, StartTime.UtcDateTime);
        _repository.GetByIdAsync(task.Id, Arg.Any<CancellationToken>()).Returns(Task.FromResult<TaskItem?>(task));

        await Assert.ThrowsAsync<DomainValidationException>(() =>
            _service.UpdateAsync(task.Id, new UpdateTaskRequest { Title = "Задача" }, CancellationToken.None));

        await _publisher.DidNotReceive().PublishAsync(Arg.Any<TaskChangedEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatusAsync_PublishesUpdatedEventWithNewStatus()
    {
        var task = TaskItem.Create("Задача", null, StartTime.UtcDateTime);
        _repository.GetByIdAsync(task.Id, Arg.Any<CancellationToken>()).Returns(Task.FromResult<TaskItem?>(task));

        var result = await _service.ChangeStatusAsync(
            task.Id,
            new ChangeTaskStatusRequest { Status = TaskItemStatus.Completed },
            CancellationToken.None);

        Assert.Equal(TaskItemStatus.Completed, result!.Status);
        await _publisher.Received(1).PublishAsync(
            Arg.Is<TaskChangedEvent>(e => e.EventType == TaskEventType.Updated && e.Status == nameof(TaskItemStatus.Completed)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_RemovesTaskAndPublishesDeletedEvent()
    {
        var task = TaskItem.Create("Задача", null, StartTime.UtcDateTime);
        _repository.GetByIdAsync(task.Id, Arg.Any<CancellationToken>()).Returns(Task.FromResult<TaskItem?>(task));

        var deleted = await _service.DeleteAsync(task.Id, CancellationToken.None);

        Assert.True(deleted);
        _repository.Received(1).Remove(task);
        await _repository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        await _publisher.Received(1).PublishAsync(
            Arg.Is<TaskChangedEvent>(e => e.EventType == TaskEventType.Deleted && e.TaskId == task.Id),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_TaskNotFound_ReturnsFalse()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<TaskItem?>(null));

        var deleted = await _service.DeleteAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.False(deleted);
        _repository.DidNotReceive().Remove(Arg.Any<TaskItem>());
        await _publisher.DidNotReceive().PublishAsync(Arg.Any<TaskChangedEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetAllAsync_MapsTasksToDtos()
    {
        var tasks = new List<TaskItem>
        {
            TaskItem.Create("Первая", null, StartTime.UtcDateTime),
            TaskItem.Create("Вторая", null, StartTime.UtcDateTime)
        };
        _repository.GetAllAsync(TaskItemStatus.New, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<TaskItem>>(tasks));

        var result = await _service.GetAllAsync(TaskItemStatus.New, CancellationToken.None);

        Assert.Equal(new[] { "Первая", "Вторая" }, result.Select(t => t.Title));
    }
}
