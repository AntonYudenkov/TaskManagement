namespace TaskManagement.Domain;

/// <summary>
/// Задача пользователя: доменная сущность, которая сама следит за своими инвариантами.
/// </summary>
/// <remarks>
/// Свойства изменяются только через методы сущности, поэтому задача
/// не может оказаться в некорректном состоянии (пустое название, неизвестный статус и т.п.).
/// </remarks>
public sealed class TaskItem
{
    /// <summary>Максимальная длина названия задачи.</summary>
    public const int TitleMaxLength = 200;

    /// <summary>Максимальная длина описания задачи.</summary>
    public const int DescriptionMaxLength = 2000;

    /// <summary>
    /// Конструктор для EF Core.
    /// </summary>
    private TaskItem()
    {
    }

    /// <summary>Идентификатор задачи.</summary>
    public Guid Id { get; private set; }

    /// <summary>Название задачи.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Описание задачи (необязательное).</summary>
    public string? Description { get; private set; }

    /// <summary>Текущий статус задачи.</summary>
    public TaskItemStatus Status { get; private set; }

    /// <summary>Дата и время создания задачи (UTC).</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>Дата и время последнего изменения задачи (UTC).</summary>
    public DateTime UpdatedAt { get; private set; }

    /// <summary>
    /// Создаёт новую задачу в статусе <see cref="TaskItemStatus.New"/>.
    /// </summary>
    /// <param name="title">Название задачи.</param>
    /// <param name="description">Описание задачи.</param>
    /// <param name="utcNow">Текущее время в UTC.</param>
    /// <returns>Новая задача.</returns>
    /// <exception cref="DomainValidationException">Если название или описание некорректны.</exception>
    public static TaskItem Create(string title, string? description, DateTime utcNow)
    {
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            Status = TaskItemStatus.New,
            CreatedAt = utcNow,
            UpdatedAt = utcNow
        };

        task.SetTitle(title);
        task.SetDescription(description);
        return task;
    }

    /// <summary>
    /// Полностью обновляет задачу.
    /// </summary>
    /// <param name="title">Новое название.</param>
    /// <param name="description">Новое описание.</param>
    /// <param name="status">Новый статус.</param>
    /// <param name="utcNow">Текущее время в UTC.</param>
    /// <exception cref="DomainValidationException">Если переданы некорректные значения.</exception>
    public void Update(string title, string? description, TaskItemStatus status, DateTime utcNow)
    {
        SetTitle(title);
        SetDescription(description);
        SetStatus(status);
        UpdatedAt = utcNow;
    }

    /// <summary>
    /// Меняет только статус задачи.
    /// </summary>
    /// <param name="status">Новый статус.</param>
    /// <param name="utcNow">Текущее время в UTC.</param>
    /// <exception cref="DomainValidationException">Если статус неизвестен.</exception>
    public void ChangeStatus(TaskItemStatus status, DateTime utcNow)
    {
        SetStatus(status);
        UpdatedAt = utcNow;
    }

    private void SetTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainValidationException("Название задачи не может быть пустым.");
        }

        var trimmed = title.Trim();
        if (trimmed.Length > TitleMaxLength)
        {
            throw new DomainValidationException(
                $"Название задачи не может быть длиннее {TitleMaxLength} символов.");
        }

        Title = trimmed;
    }

    private void SetDescription(string? description)
    {
        var normalized = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (normalized is { Length: > DescriptionMaxLength })
        {
            throw new DomainValidationException(
                $"Описание задачи не может быть длиннее {DescriptionMaxLength} символов.");
        }

        Description = normalized;
    }

    private void SetStatus(TaskItemStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            throw new DomainValidationException($"Неизвестный статус задачи: {status}.");
        }

        Status = status;
    }
}
