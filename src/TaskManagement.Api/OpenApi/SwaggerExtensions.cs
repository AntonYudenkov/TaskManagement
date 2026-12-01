using Microsoft.OpenApi.Models;

namespace TaskManagement.Api.OpenApi;

/// <summary>
/// Настройка Swagger с подключением XML-документации.
/// </summary>
public static class SwaggerExtensions
{
    /// <summary>
    /// Регистрирует Swagger и подключает XML-комментарии всех сборок решения,
    /// чтобы описания контроллеров и DTO отображались в Swagger UI.
    /// </summary>
    /// <param name="services">Коллекция сервисов.</param>
    /// <param name="title">Заголовок документации.</param>
    /// <returns>Та же коллекция для цепочки вызовов.</returns>
    public static IServiceCollection AddSwaggerWithXmlComments(this IServiceCollection services, string title)
    {
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = title, Version = "v1" });

            foreach (var xmlFile in Directory.EnumerateFiles(AppContext.BaseDirectory, "TaskManagement.*.xml"))
            {
                options.IncludeXmlComments(xmlFile, includeControllerXmlComments: true);
            }
        });

        return services;
    }
}
