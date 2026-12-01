using System.Diagnostics;

namespace TaskManagement.Contracts;

/// <summary>
/// Общий источник трассировки для отправки и обработки событий задач.
/// </summary>
public static class TaskEventsTelemetry
{
    /// <summary>Имя <see cref="System.Diagnostics.ActivitySource"/>, его нужно подключить в OpenTelemetry.</summary>
    public const string ActivitySourceName = "TaskManagement.Events";

    /// <summary>Источник спанов для операций с событиями.</summary>
    public static ActivitySource ActivitySource { get; } = new(ActivitySourceName);
}
