using TaskManagement.Domain;

namespace TaskManagement.Application.Tasks;

/// <summary>
/// Задача в ответах API.
/// </summary>
/// <param name="Id">Идентификатор задачи.</param>
/// <param name="Title">Название задачи.</param>
/// <param name="Description">Описание задачи.</param>
/// <param name="Status">Статус задачи.</param>
/// <param name="CreatedAt">Дата создания (UTC).</param>
/// <param name="UpdatedAt">Дата последнего изменения (UTC).</param>
public sealed record TaskDto(
    Guid Id,
    string Title,
    string? Description,
    TaskItemStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt);
