using System.Text.Json;
using System.Text.Json.Serialization;

namespace TaskManagement.Contracts;

/// <summary>
/// Единые правила сериализации событий, чтобы отправитель и получатели
/// гарантированно понимали друг друга.
/// </summary>
public static class TaskEventSerializer
{
    /// <summary>
    /// Настройки JSON: camelCase, перечисления строками.
    /// </summary>
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    /// <summary>
    /// Сериализует событие в JSON.
    /// </summary>
    /// <param name="taskEvent">Событие.</param>
    /// <returns>JSON-строка.</returns>
    public static string Serialize(TaskChangedEvent taskEvent) =>
        JsonSerializer.Serialize(taskEvent, Options);

    /// <summary>
    /// Десериализует событие из JSON.
    /// </summary>
    /// <param name="json">JSON-строка.</param>
    /// <returns>Событие.</returns>
    /// <exception cref="JsonException">Если JSON некорректен или не содержит обязательных полей.</exception>
    public static TaskChangedEvent Deserialize(string json) =>
        JsonSerializer.Deserialize<TaskChangedEvent>(json, Options)
        ?? throw new JsonException("Пустое сообщение о событии задачи.");

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
