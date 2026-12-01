using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TaskManagement.Domain;

namespace TaskManagement.Api.ErrorHandling;

/// <summary>
/// Превращает <see cref="DomainValidationException"/> в ответ 400 Bad Request в формате ProblemDetails.
/// Остальные исключения обрабатываются стандартно (500).
/// </summary>
public sealed class DomainValidationExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<DomainValidationExceptionHandler> _logger;

    /// <summary>
    /// Создаёт обработчик.
    /// </summary>
    /// <param name="problemDetailsService">Сервис формирования ProblemDetails.</param>
    /// <param name="logger">Логгер.</param>
    public DomainValidationExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<DomainValidationExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DomainValidationException validationException)
        {
            return false;
        }

        _logger.LogWarning("Ошибка валидации: {Message}", validationException.Message);

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Некорректные данные задачи",
                Detail = validationException.Message
            }
        });
    }
}
