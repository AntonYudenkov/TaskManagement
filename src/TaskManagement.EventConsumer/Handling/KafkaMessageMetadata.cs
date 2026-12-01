namespace TaskManagement.EventConsumer.Handling;

/// <summary>
/// Откуда прочитано сообщение.
/// </summary>
/// <param name="Topic">Топик.</param>
/// <param name="Partition">Партиция.</param>
/// <param name="Offset">Смещение.</param>
public sealed record KafkaMessageMetadata(string Topic, int Partition, long Offset)
{
    /// <inheritdoc />
    public override string ToString() => $"{Topic}[{Partition}]@{Offset}";
}
