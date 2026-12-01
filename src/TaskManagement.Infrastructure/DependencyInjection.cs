using Confluent.Kafka;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TaskManagement.Application.Abstractions;
using TaskManagement.Infrastructure.Messaging.Http;
using TaskManagement.Infrastructure.Messaging.Kafka;
using TaskManagement.Infrastructure.Persistence;

namespace TaskManagement.Infrastructure;

/// <summary>
/// Регистрация инфраструктурных сервисов: БД и каналы доставки событий.
/// </summary>
public static class DependencyInjection
{
    /// <summary>Имя строки подключения к базе задач.</summary>
    public const string ConnectionStringName = "TasksDb";

    /// <summary>
    /// Регистрирует EF Core, хранилище задач и включённые в конфигурации каналы доставки событий.
    /// </summary>
    /// <param name="services">Коллекция сервисов.</param>
    /// <param name="configuration">Конфигурация приложения.</param>
    /// <returns>Та же коллекция для цепочки вызовов.</returns>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Не задана строка подключения '{ConnectionStringName}'.");

        services.AddDbContext<TaskDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

        services.AddScoped<ITaskRepository, TaskRepository>();

        services.AddEventListenerSink(configuration);
        services.AddKafkaSink(configuration);

        return services;
    }

    private static void AddEventListenerSink(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(EventListenerOptions.SectionName);
        services.Configure<EventListenerOptions>(section);

        var options = section.Get<EventListenerOptions>() ?? new EventListenerOptions();
        if (!options.Enabled)
        {
            return;
        }

        services.AddHttpClient<HttpTaskEventSink>((sp, client) =>
        {
            var current = sp.GetRequiredService<IOptions<EventListenerOptions>>().Value;
            client.BaseAddress = new Uri(current.BaseUrl.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(current.TimeoutSeconds);
        });

        services.AddTransient<ITaskEventSink>(sp => sp.GetRequiredService<HttpTaskEventSink>());
    }

    private static void AddKafkaSink(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(KafkaProducerOptions.SectionName);
        services.Configure<KafkaProducerOptions>(section);

        var options = section.Get<KafkaProducerOptions>() ?? new KafkaProducerOptions();
        if (!options.Enabled)
        {
            return;
        }

        services.AddSingleton<IProducer<string, string>>(sp =>
        {
            var current = sp.GetRequiredService<IOptions<KafkaProducerOptions>>().Value;
            var config = new ProducerConfig
            {
                BootstrapServers = current.BootstrapServers,
                ClientId = current.ClientId,
                Acks = Acks.All,
                EnableIdempotence = true,
                MessageTimeoutMs = current.MessageTimeoutMs
            };

            return new ProducerBuilder<string, string>(config).Build();
        });

        services.AddSingleton<ITaskEventSink, KafkaTaskEventSink>();
    }
}
