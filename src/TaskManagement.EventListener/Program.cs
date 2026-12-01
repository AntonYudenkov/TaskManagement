using System.Text.Json.Serialization;
using Microsoft.OpenApi.Models;
using OpenTelemetry.Trace;
using TaskManagement.EventListener.Storage;
using TaskManagement.ServiceDefaults;

const string ServiceName = "TaskManagement.EventListener";

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults(ServiceName);
builder.Services.AddOpenTelemetry().WithTracing(tracing => tracing.AddAspNetCoreInstrumentation());

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<EventStoreOptions>(builder.Configuration.GetSection(EventStoreOptions.SectionName));
builder.Services.AddSingleton<ITaskEventStore, InMemoryTaskEventStore>();

builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Task Events Listener", Version = "v1" });
    foreach (var xmlFile in Directory.EnumerateFiles(AppContext.BaseDirectory, "TaskManagement.*.xml"))
    {
        options.IncludeXmlComments(xmlFile, includeControllerXmlComments: true);
    }
});
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();
app.MapHealthChecks("/health");
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

await app.RunAsync();
