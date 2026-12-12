using FluentAssertions;
using TaskTracker.Application.Dtos;
using TaskTracker.Application.Validation;
using TaskTracker.Domain.Enums;

namespace TaskTracker.UnitTests.Validation;

public class ValidatorTests
{
    private static readonly DateOnly Start = new(2026, 1, 1);

    [Fact]
    public void Valid_project_passes()
    {
        var result = new CreateProjectRequestValidator()
            .Validate(new CreateProjectRequest("Website", null, Start, Start.AddDays(30)));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Project_name_is_required(string name)
    {
        var result = new CreateProjectRequestValidator()
            .Validate(new CreateProjectRequest(name, null, Start, null));

        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateProjectRequest.Name));
    }

    [Fact]
    public void Project_name_longer_than_100_characters_fails()
    {
        var result = new CreateProjectRequestValidator()
            .Validate(new CreateProjectRequest(new string('x', 101), null, Start, null));

        result.Errors.Should().Contain(e => e.PropertyName == nameof(CreateProjectRequest.Name));
    }

    [Fact]
    public void Project_due_date_before_start_date_fails()
    {
        var result = new UpdateProjectRequestValidator()
            .Validate(new UpdateProjectRequest("Website", null, Start, Start.AddDays(-1)));

        result.Errors.Should().ContainSingle(e => e.PropertyName == nameof(UpdateProjectRequest.DueDate))
            .Which.ErrorMessage.Should().Be("Due date must be on or after the start date.");
    }

    [Fact]
    public void Task_requires_title_and_project()
    {
        var result = new CreateTaskRequestValidator()
            .Validate(new CreateTaskRequest(0, "", null, TaskItemStatus.ToDo, TaskPriority.Low, null));

        result.Errors.Select(e => e.PropertyName).Should()
            .Contain([nameof(CreateTaskRequest.ProjectId), nameof(CreateTaskRequest.Title)]);
    }

    [Fact]
    public void Task_with_undefined_enum_value_fails()
    {
        var result = new UpdateTaskStatusRequestValidator()
            .Validate(new UpdateTaskStatusRequest((TaskItemStatus)42));

        result.IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void Task_query_rejects_bad_paging(int page, int pageSize)
    {
        var result = new TaskQueryValidator().Validate(new TaskQuery { Page = page, PageSize = pageSize });

        result.IsValid.Should().BeFalse();
    }
}
