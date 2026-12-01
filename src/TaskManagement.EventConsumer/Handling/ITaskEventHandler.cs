using TaskManagement.Contracts;

namespace TaskManagement.EventConsumer.Handling;

/// <summary>
/// Обработчик события изменения задачи, прочитанного из Kafka.
/// </summary>
/// <remarks>
/// Отделён от транспорта: потребитель Kafka отвечает только за чтение сообщений,
/// а что делать с событием, решает обработчик.
/// </remarks>
public interface ITaskEventHandler
{
    /// <summary>
    /// Обрабатывает событие.
    /// </summary>
    /// <param name="taskEvent">Событие.</param>
    /// <param name="metadata">Откуда прочитано сообщение.</param>
    /// <param name="cancellationToken">Токен отмены.</param>
    Task HandleAsync(TaskChangedEvent taskEvent, KafkaMessageMetadata metadata, CancellationToken cancellationToken);
}
