namespace TaskManagement.ServiceDefaults;

/// <summary>
/// Настройки наблюдаемости (секция <c>Observability</c>).
/// </summary>
public sealed class ObservabilityOptions
{
    /// <summary>Имя секции конфигурации.</summary>
    public const string SectionName = "Observability";

    /// <summary>Писать ли логи в файл (в дополнение к консоли).</summary>
    public bool WriteLogsToFile { get; set; } = true;

    /// <summary>Каталог для файлов логов.</summary>
    public string LogDirectory { get; set; } = "logs";

    /// <summary>
    /// Выводить ли спаны трассировки в консоль. Удобно для отладки без Jaeger.
    /// </summary>
    public bool ConsoleTraceExporter { get; set; }
}
