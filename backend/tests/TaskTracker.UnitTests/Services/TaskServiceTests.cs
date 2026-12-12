using FluentAssertions;
using FluentValidation;
using Moq;
using TaskTracker.Application.Abstractions;
using TaskTracker.Application.Common;
using TaskTracker.Application.Dtos;
using TaskTracker.Application.Services;
using TaskTracker.Application.Validation;
using TaskTracker.Domain.Entities;
using TaskTracker.Domain.Enums;

namespace TaskTracker.UnitTests.Services;

public class TaskServiceTests
{
    private readonly Mock<ITaskRepository> _tasks = new();
    private readonly Mock<IProjectRepository> _projects = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly TaskService _sut;

    public TaskServiceTests()
    {
        _sut = new TaskService(_tasks.Object, _projects.Object, _uow.Object, new FixedClock(),
            new TaskQueryValidator(), new CreateTaskRequestValidator(),
            new UpdateTaskRequestValidator(), new UpdateTaskStatusRequestValidator());
    }

    private static TaskItem Task(int id, TaskItemStatus status = TaskItemStatus.ToDo)
    {
        var t = new TaskItem { Id = id, ProjectId = 1, Title = $"Task {id}", Project = new Project { Id = 1, Name = "Website" } };
        t.SetStatus(status, FixedClock.Default.UtcDateTime);
        return t;
    }

    [Fact]
    public async Task Search_returns_paged_result_with_project_name()
    {
        var query = new TaskQuery { Page = 2, PageSize = 1 };
        _tasks.Setup(r => r.SearchAsync(query, It.IsAny<CancellationToken>())).ReturnsAsync(([Task(7)], 5));

        var result = await _sut.SearchAsync(query);

        result.TotalCount.Should().Be(5);
        result.TotalPages.Should().Be(5);
        result.Items.Should().ContainSingle().Which.ProjectName.Should().Be("Website");
    }

    [Fact]
    public async Task Search_with_invalid_paging_throws_validation_error()
    {
        var act = () => _sut.SearchAsync(new TaskQuery { PageSize = 500 });

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Create_in_missing_project_is_a_validation_error_on_ProjectId()
    {
        _projects.Setup(p => p.ExistsAsync(42, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var act = () => _sut.CreateAsync(new CreateTaskRequest(42, "Write tests", null, TaskItemStatus.ToDo, TaskPriority.High, null));

        (await act.Should().ThrowAsync<ValidationException>())
            .Which.Errors.Should().ContainSingle(e => e.PropertyName == "ProjectId");
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Create_as_done_sets_completion_time_from_the_clock()
    {
        TaskItem? added = null;
        _projects.Setup(p => p.ExistsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _tasks.Setup(r => r.Add(It.IsAny<TaskItem>())).Callback<TaskItem>(t => { t.Id = 10; added = t; });
        _tasks.Setup(r => r.GetByIdAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(() => added);

        var dto = await _sut.CreateAsync(new CreateTaskRequest(1, "Ship it", null, TaskItemStatus.Done, TaskPriority.Medium, null));

        dto.CompletedAtUtc.Should().Be(FixedClock.Default.UtcDateTime);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateStatus_changes_status_and_saves()
    {
        var task = Task(3);
        _tasks.Setup(r => r.GetByIdAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        var dto = await _sut.UpdateStatusAsync(3, new UpdateTaskStatusRequest(TaskItemStatus.Done));

        dto.Status.Should().Be(TaskItemStatus.Done);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Overdue_flag_uses_the_injected_clock()
    {
        var task = Task(4);
        task.DueDate = DateOnly.FromDateTime(FixedClock.Default.UtcDateTime).AddDays(-1);
        _tasks.Setup(r => r.GetByIdAsync(4, It.IsAny<CancellationToken>())).ReturnsAsync(task);

        var dto = await _sut.GetByIdAsync(4);

        dto.IsOverdue.Should().BeTrue();
    }

    [Fact]
    public async Task Moving_a_task_to_a_missing_project_fails()
    {
        _tasks.Setup(r => r.GetByIdAsync(3, It.IsAny<CancellationToken>())).ReturnsAsync(Task(3));
        _projects.Setup(p => p.ExistsAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var act = () => _sut.UpdateAsync(3, new UpdateTaskRequest(99, "Task 3", null, TaskItemStatus.ToDo, TaskPriority.Low, null));

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Delete_unknown_task_throws_not_found()
    {
        _tasks.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync((TaskItem?)null);

        var act = () => _sut.DeleteAsync(1);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
