using Microsoft.Extensions.Options;
using TaskManagement.Contracts;
using TaskManagement.EventListener.Storage;

namespace TaskManagement.UnitTests.EventListener;

public sealed class InMemoryTaskEventStoreTests
{
    private static InMemoryTaskEventStore CreateStore(int capacity) =>
        new(Options.Create(new EventStoreOptions { Capacity = capacity }));

    private static ReceivedTaskEvent CreateEvent(Guid? taskId = null) => new(
        new TaskChangedEvent
        {
            EventId = Guid.NewGuid(),
            EventType = TaskEventType.Created,
            TaskId = taskId ?? Guid.NewGuid(),
            Title = "Задача",
            Status = "New",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            OccurredAt = DateTime.UtcNow
        },
        DateTime.UtcNow);

    [Fact]
    public void TryAdd_Duplicate_ReturnsFalse()
    {
        var store = CreateStore(10);
        var received = CreateEvent();

        Assert.True(store.TryAdd(received));
        Assert.False(store.TryAdd(received));
        Assert.Single(store.GetLatest(null, 10));
    }

    [Fact]
    public void TryAdd_OverCapacity_DropsOldestEvents()
    {
        var store = CreateStore(2);
        var first = CreateEvent();
        var second = CreateEvent();
        var third = CreateEvent();

        store.TryAdd(first);
        store.TryAdd(second);
        store.TryAdd(third);

        var latest = store.GetLatest(null, 10);
        Assert.Equal(new[] { third, second }, latest);
        Assert.Null(store.FindByEventId(first.Event.EventId));
    }

    [Fact]
    public void GetLatest_FiltersByTask()
    {
        var store = CreateStore(10);
        var taskId = Guid.NewGuid();
        var mine = CreateEvent(taskId);
        store.TryAdd(mine);
        store.TryAdd(CreateEvent());

        var result = store.GetLatest(taskId, 10);

        Assert.Equal(new[] { mine }, result);
    }
}
