using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Events;
using TaskManagement.Contracts;

namespace TaskManagement.UnitTests.Application;

public sealed class TaskEventDispatcherTests
{
    private static TaskChangedEvent CreateEvent() => new()
    {
        EventId = Guid.NewGuid(),
        EventType = TaskEventType.Created,
        TaskId = Guid.NewGuid(),
        Title = "Задача",
        Status = "New",
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow,
        OccurredAt = DateTime.UtcNow
    };

    [Fact]
    public async Task PublishAsync_SendsEventToAllSinks()
    {
        var first = Substitute.For<ITaskEventSink>();
        var second = Substitute.For<ITaskEventSink>();
        var dispatcher = new TaskEventDispatcher(new[] { first, second }, NullLogger<TaskEventDispatcher>.Instance);
        var taskEvent = CreateEvent();

        await dispatcher.PublishAsync(taskEvent, CancellationToken.None);

        await first.Received(1).SendAsync(taskEvent, Arg.Any<CancellationToken>());
        await second.Received(1).SendAsync(taskEvent, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PublishAsync_FailingSink_DoesNotBreakOtherSinksOrThrow()
    {
        var failing = Substitute.For<ITaskEventSink>();
        failing.Name.Returns("failing");
        failing.SendAsync(Arg.Any<TaskChangedEvent>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new HttpRequestException("слушатель недоступен"));

        var healthy = Substitute.For<ITaskEventSink>();
        var dispatcher = new TaskEventDispatcher(new[] { failing, healthy }, NullLogger<TaskEventDispatcher>.Instance);
        var taskEvent = CreateEvent();

        var exception = await Record.ExceptionAsync(() => dispatcher.PublishAsync(taskEvent, CancellationToken.None));

        Assert.Null(exception);
        await healthy.Received(1).SendAsync(taskEvent, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PublishAsync_NoSinks_DoesNothing()
    {
        var dispatcher = new TaskEventDispatcher(Array.Empty<ITaskEventSink>(), NullLogger<TaskEventDispatcher>.Instance);

        var exception = await Record.ExceptionAsync(() => dispatcher.PublishAsync(CreateEvent(), CancellationToken.None));

        Assert.Null(exception);
    }
}
