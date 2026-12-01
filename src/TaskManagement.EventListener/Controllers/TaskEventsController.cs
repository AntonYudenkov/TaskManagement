using Microsoft.AspNetCore.Mvc;
using TaskManagement.Contracts;
using TaskManagement.EventListener.Storage;

namespace TaskManagement.EventListener.Controllers;

/// <summary>
/// Синхронный приём событий изменения задач от API и их просмотр.
/// </summary>
[ApiController]
[Route("api/task-events")]
[Produces("application/json")]
public sealed class TaskEventsController : ControllerBase
{
    private const int MaxTake = 500;

    private readonly ITaskEventStore _store;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<TaskEventsController> _logger;

    /// <summary>
    /// Создаёт контроллер.
    /// </summary>
    /// <param name="store">Хранилище событий.</param>
    /// <param name="timeProvider">Источник текущего времени.</param>
    /// <param name="logger">Логгер.</param>
    public TaskEventsController(ITaskEventStore store, TimeProvider timeProvider, ILogger<TaskEventsController> logger)
    {
        _store = store;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <summary>
    /// Принимает событие изменения задачи и логирует его.
    /// </summary>
    /// <param name="taskEvent">Событие.</param>
    /// <response code="202">Событие принято (повторная доставка того же события тоже возвращает 202).</response>
    /// <response code="400">Некорректное событие.</response>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public IActionResult Receive([FromBody] TaskChangedEvent taskEvent)
    {
        var received = new ReceivedTaskEvent(taskEvent, _timeProvider.GetUtcNow().UtcDateTime);

        if (!_store.TryAdd(received))
        {
            _logger.LogInformation("Событие {EventId} уже было получено, повтор проигнорирован", taskEvent.EventId);
            return Accepted();
        }

        _logger.LogInformation(
            "[HTTP] Получено событие {EventType} по задаче {TaskId}: \"{Title}\", статус {Status}, изменена {UpdatedAt:O}",
            taskEvent.EventType,
            taskEvent.TaskId,
            taskEvent.Title,
            taskEvent.Status,
            taskEvent.UpdatedAt);

        return Accepted();
    }

    /// <summary>
    /// Возвращает последние полученные события.
    /// </summary>
    /// <param name="taskId">Необязательный фильтр по задаче.</param>
    /// <param name="take">Количество событий (1–500, по умолчанию 50).</param>
    /// <returns>События от новых к старым.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ReceivedTaskEvent>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<ReceivedTaskEvent>> GetLatest([FromQuery] Guid? taskId, [FromQuery] int take = 50)
    {
        var events = _store.GetLatest(taskId, Math.Clamp(take, 1, MaxTake));
        return Ok(events);
    }

    /// <summary>
    /// Возвращает событие по идентификатору.
    /// </summary>
    /// <param name="eventId">Идентификатор события.</param>
    /// <response code="200">Событие найдено.</response>
    /// <response code="404">Событие не найдено.</response>
    [HttpGet("{eventId:guid}")]
    [ProducesResponseType(typeof(ReceivedTaskEvent), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<ReceivedTaskEvent> GetById(Guid eventId)
    {
        var receivedEvent = _store.FindByEventId(eventId);
        if (receivedEvent is null)
        {
            return NotFound();
        }

        return Ok(receivedEvent);
    }
}
