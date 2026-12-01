using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using TaskManagement.Api.Controllers;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain;

namespace TaskManagement.UnitTests.Api;

public sealed class TasksControllerTests
{
    private readonly ITaskService _service = Substitute.For<ITaskService>();
    private readonly TasksController _controller;

    public TasksControllerTests()
    {
        _controller = new TasksController(_service);
    }

    private static TaskDto CreateDto() =>
        new(Guid.NewGuid(), "Задача", null, TaskItemStatus.New, DateTime.UtcNow, DateTime.UtcNow);

    [Fact]
    public async Task GetById_NotFound_Returns404()
    {
        _service.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<TaskDto?>(null));

        var result = await _controller.GetById(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task GetById_Found_Returns200WithTask()
    {
        var dto = CreateDto();
        _service.GetByIdAsync(dto.Id, Arg.Any<CancellationToken>()).Returns(Task.FromResult<TaskDto?>(dto));

        var result = await _controller.GetById(dto.Id, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(dto, ok.Value);
    }

    [Fact]
    public async Task Create_Returns201WithLocation()
    {
        var dto = CreateDto();
        _service.CreateAsync(Arg.Any<CreateTaskRequest>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(dto));

        var result = await _controller.Create(new CreateTaskRequest { Title = "Задача" }, CancellationToken.None);

        var created = Assert.IsType<CreatedAtRouteResult>(result.Result);
        Assert.Equal(nameof(TasksController.GetById), created.RouteName);
        Assert.Equal(dto.Id, created.RouteValues!["id"]);
        Assert.Equal(dto, created.Value);
    }

    [Fact]
    public async Task Update_NotFound_Returns404()
    {
        _service.UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateTaskRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<TaskDto?>(null));

        var result = await _controller.Update(
            Guid.NewGuid(),
            new UpdateTaskRequest { Title = "x", Status = TaskItemStatus.Completed },
            CancellationToken.None);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Theory]
    [InlineData(true, typeof(NoContentResult))]
    [InlineData(false, typeof(NotFoundResult))]
    public async Task Delete_ReturnsExpectedStatus(bool deleted, Type expectedResult)
    {
        _service.DeleteAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(deleted));

        var result = await _controller.Delete(Guid.NewGuid(), CancellationToken.None);

        Assert.IsType(expectedResult, result);
    }
}
