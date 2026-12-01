using System.Text.Json;
using TaskManagement.Contracts;

namespace TaskManagement.UnitTests.Contracts;

public sealed class TaskEventSerializerTests
{
    [Fact]
    public void SerializeAndDeserialize_RoundTrip()
    {
        var original = new TaskChangedEvent
        {
            EventId = Guid.NewGuid(),
            EventType = TaskEventType.Updated,
            TaskId = Guid.NewGuid(),
            Title = "Задача",
            Description = "Описание",
            Status = "InProgress",
            CreatedAt = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2026, 12, 1, 11, 0, 0, DateTimeKind.Utc),
            OccurredAt = new DateTime(2026, 12, 1, 11, 0, 0, DateTimeKind.Utc)
        };

        var json = TaskEventSerializer.Serialize(original);
        var restored = TaskEventSerializer.Deserialize(json);

        Assert.Equal(original, restored);
    }

    [Fact]
    public void Serialize_WritesEnumAsStringInCamelCase()
    {
        var json = TaskEventSerializer.Serialize(new TaskChangedEvent
        {
            EventId = Guid.NewGuid(),
            EventType = TaskEventType.Deleted,
            TaskId = Guid.NewGuid(),
            Title = "Задача",
            Status = "Completed",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            OccurredAt = DateTime.UtcNow
        });

        Assert.Contains("\"eventType\":\"Deleted\"", json);
    }

    [Fact]
    public void Deserialize_MissingRequiredField_Throws()
    {
        const string json = """{"eventId":"0b6f1f7e-0000-0000-0000-000000000000","eventType":"Created"}""";

        Assert.ThrowsAny<JsonException>(() => TaskEventSerializer.Deserialize(json));
    }
}
