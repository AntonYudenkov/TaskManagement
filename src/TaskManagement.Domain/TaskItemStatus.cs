namespace TaskManagement.Domain;

/// <summary>
/// Статус задачи.
/// </summary>
/// <remarks>
/// Назван <c>TaskItemStatus</c>, чтобы не конфликтовать с <see cref="System.Threading.Tasks.TaskStatus"/>.
/// </remarks>
public enum TaskItemStatus
{
    /// <summary>Новая задача.</summary>
    New = 0,

    /// <summary>Задача в работе.</summary>
    InProgress = 1,

    /// <summary>Задача выполнена.</summary>
    Completed = 2
}
