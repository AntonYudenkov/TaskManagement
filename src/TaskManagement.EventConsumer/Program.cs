using TaskManagement.EventConsumer.Handling;
using TaskManagement.EventConsumer.Kafka;
using TaskManagement.ServiceDefaults;

const string ServiceName = "TaskManagement.EventConsumer";

var builder = Host.CreateApplicationBuilder(args);

builder.AddServiceDefaults(ServiceName);

builder.Services.Configure<KafkaConsumerOptions>(builder.Configuration.GetSection(KafkaConsumerOptions.SectionName));
builder.Services.AddSingleton<KafkaTopicInitializer>();
builder.Services.AddSingleton<ITaskEventHandler, LoggingTaskEventHandler>();
builder.Services.AddHostedService<TaskEventsConsumerService>();

var host = builder.Build();
await host.RunAsync();
