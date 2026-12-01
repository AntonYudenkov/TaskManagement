using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TaskManagement.Application.Abstractions;
using TaskManagement.Application.Events;
using TaskManagement.Application.Tasks;

namespace TaskManagement.Application;

/// <summary>
/// Регистрация сервисов прикладного слоя.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Регистрирует сценарии работы с задачами и диспетчер событий.
    /// </summary>
    /// <param name="services">Коллекция сервисов.</param>
    /// <returns>Та же коллекция для цепочки вызовов.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ITaskService, TaskService>();
        services.AddScoped<ITaskEventPublisher, TaskEventDispatcher>();
        return services;
    }
}
