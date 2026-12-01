using System.Text.Json.Serialization;
using OpenTelemetry.Trace;
using TaskManagement.Api.ErrorHandling;
using TaskManagement.Api.OpenApi;
using TaskManagement.Application;
using TaskManagement.Infrastructure;
using TaskManagement.Infrastructure.Persistence;
using TaskManagement.ServiceDefaults;

const string ServiceName = "TaskManagement.Api";

var builder = WebApplication.CreateBuilder(args);

// Наблюдаемость: Serilog (консоль + файл) и OpenTelemetry
builder.AddServiceDefaults(ServiceName);
builder.Services.AddOpenTelemetry().WithTracing(tracing => tracing
    .AddAspNetCoreInstrumentation()
    .AddEntityFrameworkCoreInstrumentation());

// Слои приложения
builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

// Web API
builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainValidationExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerWithXmlComments("Task Management API");
builder.Services.AddHealthChecks().AddDbContextCheck<TaskDbContext>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.MapHealthChecks("/health");
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

if (app.Configuration.GetValue("Database:MigrateOnStartup", true))
{
    await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);
}

await app.RunAsync();
