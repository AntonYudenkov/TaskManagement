using Microsoft.AspNetCore.Mvc;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain;

namespace TaskManagement.Api.Controllers;

/// <summary>
/// Управление задачами пользователя.
/// </summary>
[ApiController]
[Route("api/tasks")]
[Produces("application/json")]
public sealed class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;

    /// <summary>
    /// Создаёт контроллер.
    /// </summary>
    /// <param name="taskService">Сервис задач.</param>
    public TasksController(ITaskService taskService)
    {
        _taskService = taskService;
    }

    /// <summary>
    /// Возвращает список задач.
    /// </summary>
    /// <param name="status">Необязательный фильтр по статусу: New, InProgress, Completed.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Задачи от новых к старым.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TaskDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TaskDto>>> GetAll(
        [FromQuery] TaskItemStatus? status,
        CancellationToken cancellationToken)
    {
        var tasks = await _taskService.GetAllAsync(status, cancellationToken);
        return Ok(tasks);
    }

    /// <summary>
    /// Возвращает задачу по идентификатору.
    /// </summary>
    /// <param name="id">Идентификатор задачи.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Задача.</returns>
    /// <response code="200">Задача найдена.</response>
    /// <response code="404">Задача не найдена.</response>
    [HttpGet("{id:guid}", Name = nameof(GetById))]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var task = await _taskService.GetByIdAsync(id, cancellationToken);
        if (task is null)
        {
            return NotFound();
        }

        return Ok(task);
    }

    /// <summary>
    /// Создаёт задачу в статусе New.
    /// </summary>
    /// <param name="request">Данные задачи.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Созданная задача.</returns>
    /// <response code="201">Задача создана.</response>
    /// <response code="400">Некорректные данные.</response>
    [HttpPost]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TaskDto>> Create(
        [FromBody] CreateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var task = await _taskService.CreateAsync(request, cancellationToken);
        return CreatedAtRoute(nameof(GetById), new { id = task.Id }, task);
    }

    /// <summary>
    /// Полностью обновляет задачу (название, описание, статус).
    /// </summary>
    /// <param name="id">Идентификатор задачи.</param>
    /// <param name="request">Новые данные задачи.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Обновлённая задача.</returns>
    /// <response code="200">Задача обновлена.</response>
    /// <response code="400">Некорректные данные.</response>
    /// <response code="404">Задача не найдена.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskDto>> Update(
        Guid id,
        [FromBody] UpdateTaskRequest request,
        CancellationToken cancellationToken)
    {
        var task = await _taskService.UpdateAsync(id, request, cancellationToken);
        if (task is null)
        {
            return NotFound();
        }

        return Ok(task);
    }

    /// <summary>
    /// Меняет только статус задачи.
    /// </summary>
    /// <param name="id">Идентификатор задачи.</param>
    /// <param name="request">Новый статус.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <returns>Обновлённая задача.</returns>
    /// <response code="200">Статус изменён.</response>
    /// <response code="400">Некорректный статус.</response>
    /// <response code="404">Задача не найдена.</response>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskDto>> ChangeStatus(
        Guid id,
        [FromBody] ChangeTaskStatusRequest request,
        CancellationToken cancellationToken)
    {
        var task = await _taskService.ChangeStatusAsync(id, request, cancellationToken);
        if (task is null)
        {
            return NotFound();
        }

        return Ok(task);
    }

    /// <summary>
    /// Удаляет задачу.
    /// </summary>
    /// <param name="id">Идентификатор задачи.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    /// <response code="204">Задача удалена.</response>
    /// <response code="404">Задача не найдена.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await _taskService.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
