using Microsoft.Extensions.Options;

namespace TaskManagement.EventListener.Storage;

/// <summary>
/// Потокобезопасное хранилище последних N событий в памяти.
/// </summary>
/// <remarks>
/// Для демонстрации этого достаточно; в реальной системе события хранились бы в БД.
/// </remarks>
public sealed class InMemoryTaskEventStore : ITaskEventStore
{
    private readonly LinkedList<ReceivedTaskEvent> _events = new();
    private readonly Dictionary<Guid, LinkedListNode<ReceivedTaskEvent>> _index = new();
    private readonly object _sync = new();
    private readonly int _capacity;

    /// <summary>
    /// Создаёт хранилище.
    /// </summary>
    /// <param name="options">Настройки хранилища.</param>
    public InMemoryTaskEventStore(IOptions<EventStoreOptions> options)
    {
        _capacity = Math.Max(1, options.Value.Capacity);
    }

    /// <inheritdoc />
    public bool TryAdd(ReceivedTaskEvent receivedEvent)
    {
        lock (_sync)
        {
            if (_index.ContainsKey(receivedEvent.Event.EventId))
            {
                return false;
            }

            _index[receivedEvent.Event.EventId] = _events.AddFirst(receivedEvent);

            while (_events.Count > _capacity)
            {
                var oldest = _events.Last!;
                _events.RemoveLast();
                _index.Remove(oldest.Value.Event.EventId);
            }

            return true;
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<ReceivedTaskEvent> GetLatest(Guid? taskId, int take)
    {
        lock (_sync)
        {
            return _events
                .Where(e => taskId is null || e.Event.TaskId == taskId)
                .Take(Math.Max(0, take))
                .ToList();
        }
    }

    /// <inheritdoc />
    public ReceivedTaskEvent? FindByEventId(Guid eventId)
    {
        lock (_sync)
        {
            return _index.TryGetValue(eventId, out var node) ? node.Value : null;
        }
    }
}
