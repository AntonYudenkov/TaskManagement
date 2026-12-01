using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using TaskManagement.Contracts;

namespace TaskManagement.ServiceDefaults;

/// <summary>
/// Общая настройка логирования (Serilog) и трассировки (OpenTelemetry) для всех сервисов решения.
/// </summary>
public static class ServiceDefaultsExtensions
{
    private const string ConsoleTemplate =
        "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext}: {Message:lj} {TraceId}{NewLine}{Exception}";

    private const string FileTemplate =
        "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] [{Service}] {SourceContext} trace={TraceId} span={SpanId}: {Message:lj}{NewLine}{Exception}";

    /// <summary>
    /// Подключает логирование в консоль и файл, а также трассировку OpenTelemetry.
    /// </summary>
    /// <remarks>
    /// Экспорт трасс по OTLP включается, если задана переменная окружения
    /// <c>OTEL_EXPORTER_OTLP_ENDPOINT</c> (например, <c>http://localhost:4317</c> для Jaeger).
    /// </remarks>
    /// <typeparam name="TBuilder">Тип построителя приложения (Web или Worker).</typeparam>
    /// <param name="builder">Построитель приложения.</param>
    /// <param name="serviceName">Имя сервиса в логах и трассах.</param>
    /// <returns>Тот же построитель для цепочки вызовов.</returns>
    public static TBuilder AddServiceDefaults<TBuilder>(this TBuilder builder, string serviceName)
        where TBuilder : IHostApplicationBuilder
    {
        var options = builder.Configuration.GetSection(ObservabilityOptions.SectionName).Get<ObservabilityOptions>()
                      ?? new ObservabilityOptions();

        builder.AddSerilogLogging(serviceName, options);
        builder.AddTracing(serviceName, options);

        return builder;
    }

    private static void AddSerilogLogging(this IHostApplicationBuilder builder, string serviceName, ObservabilityOptions options)
    {
        builder.Services.AddSerilog((services, logger) =>
        {
            logger
                .ReadFrom.Configuration(builder.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Service", serviceName)
                .WriteTo.Console(outputTemplate: ConsoleTemplate);

            if (options.WriteLogsToFile)
            {
                logger.WriteTo.File(
                    path: Path.Combine(options.LogDirectory, $"{serviceName}-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 7,
                    outputTemplate: FileTemplate);
            }
        });
    }

    private static void AddTracing(this IHostApplicationBuilder builder, string serviceName, ObservabilityOptions options)
    {
        var otlpEndpoint = builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing =>
            {
                tracing
                    .AddSource(serviceName)
                    .AddSource(TaskEventsTelemetry.ActivitySourceName)
                    .AddHttpClientInstrumentation();

                if (!string.IsNullOrWhiteSpace(otlpEndpoint))
                {
                    tracing.AddOtlpExporter();
                }

                if (options.ConsoleTraceExporter)
                {
                    tracing.AddConsoleExporter();
                }
            });
    }
}
