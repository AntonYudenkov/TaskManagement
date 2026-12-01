using TaskManagement.Contracts;

namespace TaskManagement.EventConsumer.Handling;

/// <summary>
/// Обработчик, который логирует полученные события.
/// </summary>
public sealed class LoggingTaskEventHandler : ITaskEventHandler
{
    private readonly ILogger<LoggingTaskEventHandler> _logger;

    /// <summary>
    /// Создаёт обработчик.
    /// </summary>
    /// <param name="logger">Логгер.</param>
    public LoggingTaskEventHandler(ILogger<LoggingTaskEventHandler> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task HandleAsync(TaskChangedEvent taskEvent, KafkaMessageMetadata metadata, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "[Kafka] Получено событие {EventType} по задаче {TaskId}: \"{Title}\", статус {Status}, изменена {UpdatedAt:O} ({Metadata})",
            taskEvent.EventType,
            taskEvent.TaskId,
            taskEvent.Title,
            taskEvent.Status,
            taskEvent.UpdatedAt,
            metadata.ToString());

        return Task.CompletedTask;
    }
}
