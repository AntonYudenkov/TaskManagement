namespace TaskManagement.Domain;

/// <summary>
/// Исключение, которое выбрасывается при нарушении инвариантов доменной модели.
/// </summary>
public sealed class DomainValidationException : Exception
{
    /// <summary>
    /// Создаёт исключение с описанием нарушенного правила.
    /// </summary>
    /// <param name="message">Человекочитаемое описание ошибки.</param>
    public DomainValidationException(string message) : base(message)
    {
    }
}
