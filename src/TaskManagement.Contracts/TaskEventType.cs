namespace TaskManagement.Contracts;

/// <summary>
/// Тип события изменения задачи.
/// </summary>
public enum TaskEventType
{
    /// <summary>Задача создана.</summary>
    Created = 0,

    /// <summary>Задача изменена.</summary>
    Updated = 1,

    /// <summary>Задача удалена.</summary>
    Deleted = 2
}
