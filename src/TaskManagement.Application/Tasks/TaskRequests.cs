using System.ComponentModel.DataAnnotations;
using TaskManagement.Domain;

namespace TaskManagement.Application.Tasks;

/// <summary>
/// Запрос на создание задачи.
/// </summary>
public sealed record CreateTaskRequest
{
    /// <summary>Название задачи.</summary>
    /// <example>Подготовить отчёт</example>
    [Required]
    [StringLength(TaskItem.TitleMaxLength)]
    public string Title { get; init; } = string.Empty;

    /// <summary>Описание задачи (необязательно).</summary>
    /// <example>Квартальный отчёт для руководства</example>
    [StringLength(TaskItem.DescriptionMaxLength)]
    public string? Description { get; init; }
}

/// <summary>
/// Запрос на полное обновление задачи.
/// </summary>
public sealed record UpdateTaskRequest
{
    /// <summary>Название задачи.</summary>
    [Required]
    [StringLength(TaskItem.TitleMaxLength)]
    public string Title { get; init; } = string.Empty;

    /// <summary>Описание задачи (необязательно).</summary>
    [StringLength(TaskItem.DescriptionMaxLength)]
    public string? Description { get; init; }

    /// <summary>Статус задачи.</summary>
    /// <example>InProgress</example>
    [Required]
    public TaskItemStatus? Status { get; init; }
}

/// <summary>
/// Запрос на изменение статуса задачи.
/// </summary>
public sealed record ChangeTaskStatusRequest
{
    /// <summary>Новый статус задачи.</summary>
    /// <example>Completed</example>
    [Required]
    public TaskItemStatus? Status { get; init; }
}
