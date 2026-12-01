using Microsoft.Extensions.Logging;
using TaskManagement.Application.Abstractions;
using TaskManagement.Contracts;

namespace TaskManagement.Application.Events;

/// <summary>
/// Рассылает событие во все зарегистрированные каналы доставки.
/// </summary>
/// <remarks>
/// Каналы работают параллельно и изолированы друг от друга:
/// ошибка одного канала логируется и не мешает остальным и не ломает основной запрос,
/// потому что изменение задачи к этому моменту уже сохранено в БД.
/// </remarks>
public sealed class TaskEventDispatcher : ITaskEventPublisher
{
    private readonly IReadOnlyList<ITaskEventSink> _sinks;
    private readonly ILogger<TaskEventDispatcher> _logger;

    /// <summary>
    /// Создаёт диспетчер событий.
    /// </summary>
    /// <param name="sinks">Каналы доставки, зарегистрированные в DI.</param>
    /// <param name="logger">Логгер.</param>
    public TaskEventDispatcher(IEnumerable<ITaskEventSink> sinks, ILogger<TaskEventDispatcher> logger)
    {
        _sinks = sinks.ToList();
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task PublishAsync(TaskChangedEvent taskEvent, CancellationToken cancellationToken)
    {
        if (_sinks.Count == 0)
        {
            _logger.LogDebug("Каналы доставки событий не настроены, событие {EventId} не отправлено", taskEvent.EventId);
            return;
        }

        await Task.WhenAll(_sinks.Select(sink => SendSafeAsync(sink, taskEvent, cancellationToken)));
    }

    private async Task SendSafeAsync(ITaskEventSink sink, TaskChangedEvent taskEvent, CancellationToken cancellationToken)
    {
        try
        {
            await sink.SendAsync(taskEvent, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(
                ex,
                "Не удалось доставить событие {EventType} по задаче {TaskId} через канал {Sink}",
                taskEvent.EventType,
                taskEvent.TaskId,
                sink.Name);
        }
    }
}
