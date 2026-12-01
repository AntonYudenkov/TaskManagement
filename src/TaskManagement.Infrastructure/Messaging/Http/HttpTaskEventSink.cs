using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using TaskManagement.Application.Abstractions;
using TaskManagement.Contracts;

namespace TaskManagement.Infrastructure.Messaging.Http;

/// <summary>
/// Синхронная доставка событий: HTTP POST в сервис-слушатель.
/// </summary>
/// <remarks>
/// Заголовок трассировки <c>traceparent</c> добавляет инструментация HttpClient (OpenTelemetry),
/// поэтому запрос к слушателю попадает в ту же трассу, что и исходный запрос к API.
/// </remarks>
public sealed class HttpTaskEventSink : ITaskEventSink
{
    /// <summary>Относительный путь эндпоинта приёма событий.</summary>
    public const string EventsPath = "api/task-events";

    private readonly HttpClient _httpClient;
    private readonly ILogger<HttpTaskEventSink> _logger;

    /// <summary>
    /// Создаёт канал доставки.
    /// </summary>
    /// <param name="httpClient">HTTP-клиент с настроенным базовым адресом слушателя.</param>
    /// <param name="logger">Логгер.</param>
    public HttpTaskEventSink(HttpClient httpClient, ILogger<HttpTaskEventSink> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    /// <inheritdoc />
    public string Name => "event-listener-http";

    /// <inheritdoc />
    public async Task SendAsync(TaskChangedEvent taskEvent, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            EventsPath,
            taskEvent,
            TaskEventSerializer.Options,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        _logger.LogInformation(
            "Событие {EventType} по задаче {TaskId} доставлено в сервис-слушатель (HTTP {StatusCode})",
            taskEvent.EventType,
            taskEvent.TaskId,
            (int)response.StatusCode);
    }
}
