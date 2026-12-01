using TaskManagement.Domain;

namespace TaskManagement.UnitTests.Domain;

public sealed class TaskItemTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_SetsNewStatusAndTimestamps()
    {
        var task = TaskItem.Create("  Купить молоко  ", "  2 литра ", Now);

        Assert.NotEqual(Guid.Empty, task.Id);
        Assert.Equal("Купить молоко", task.Title);
        Assert.Equal("2 литра", task.Description);
        Assert.Equal(TaskItemStatus.New, task.Status);
        Assert.Equal(Now, task.CreatedAt);
        Assert.Equal(Now, task.UpdatedAt);
    }

    [Fact]
    public void Create_EmptyDescription_StoredAsNull()
    {
        var task = TaskItem.Create("Задача", "   ", Now);

        Assert.Null(task.Description);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyTitle_Throws(string title)
    {
        Assert.Throws<DomainValidationException>(() => TaskItem.Create(title, null, Now));
    }

    [Fact]
    public void Create_TooLongTitle_Throws()
    {
        var title = new string('a', TaskItem.TitleMaxLength + 1);

        Assert.Throws<DomainValidationException>(() => TaskItem.Create(title, null, Now));
    }

    [Fact]
    public void Create_TooLongDescription_Throws()
    {
        var description = new string('a', TaskItem.DescriptionMaxLength + 1);

        Assert.Throws<DomainValidationException>(() => TaskItem.Create("Задача", description, Now));
    }

    [Fact]
    public void Update_ChangesFieldsAndUpdatedAt_KeepsCreatedAt()
    {
        var task = TaskItem.Create("Старое", "старое", Now);
        var later = Now.AddHours(1);

        task.Update("Новое", "новое", TaskItemStatus.InProgress, later);

        Assert.Equal("Новое", task.Title);
        Assert.Equal("новое", task.Description);
        Assert.Equal(TaskItemStatus.InProgress, task.Status);
        Assert.Equal(Now, task.CreatedAt);
        Assert.Equal(later, task.UpdatedAt);
    }

    [Fact]
    public void ChangeStatus_UpdatesStatusAndUpdatedAt()
    {
        var task = TaskItem.Create("Задача", null, Now);
        var later = Now.AddMinutes(5);

        task.ChangeStatus(TaskItemStatus.Completed, later);

        Assert.Equal(TaskItemStatus.Completed, task.Status);
        Assert.Equal(later, task.UpdatedAt);
    }

    [Fact]
    public void ChangeStatus_UnknownStatus_Throws()
    {
        var task = TaskItem.Create("Задача", null, Now);

        Assert.Throws<DomainValidationException>(() => task.ChangeStatus((TaskItemStatus)42, Now));
    }
}
