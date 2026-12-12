using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Application.Dtos;
using TaskTracker.Domain.Enums;

namespace TaskTracker.IntegrationTests;

public class TasksEndpointTests(TaskTrackerApiFactory factory) : IClassFixture<TaskTrackerApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Full_crud_round_trip()
    {
        var project = await _client.CreateProjectAsync("Task CRUD");

        var created = await _client.CreateTaskAsync(project.Id, "Write docs", priority: TaskPriority.High);
        created.ProjectName.Should().Be("Task CRUD");
        created.Status.Should().Be(TaskItemStatus.ToDo);

        var update = new UpdateTaskRequest(project.Id, "Write better docs", "More detail", TaskItemStatus.InProgress, TaskPriority.Low, new(2030, 1, 1));
        var updated = await (await _client.PutAsJsonAsync($"/api/tasks/{created.Id}", update, ApiClientExtensions.Json)).ReadAsync<TaskDto>();
        updated.Title.Should().Be("Write better docs");
        updated.Status.Should().Be(TaskItemStatus.InProgress);

        (await _client.DeleteAsync($"/api/tasks/{created.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _client.GetAsync($"/api/tasks/{created.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Patch_status_to_done_sets_completed_at()
    {
        var project = await _client.CreateProjectAsync("Status patch");
        var task = await _client.CreateTaskAsync(project.Id, "Finish me");

        var response = await _client.PatchAsJsonAsync($"/api/tasks/{task.Id}/status",
            new UpdateTaskStatusRequest(TaskItemStatus.Done), ApiClientExtensions.Json);

        var dto = await response.ReadAsync<TaskDto>();
        dto.Status.Should().Be(TaskItemStatus.Done);
        dto.CompletedAtUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task Enums_are_serialized_as_strings()
    {
        var project = await _client.CreateProjectAsync("Json shape");
        var task = await _client.CreateTaskAsync(project.Id, "Check JSON", TaskItemStatus.InProgress, TaskPriority.High);

        var json = await _client.GetStringAsync($"/api/tasks/{task.Id}");

        json.Should().Contain("\"status\":\"InProgress\"").And.Contain("\"priority\":\"High\"");
    }

    [Fact]
    public async Task Search_filters_by_project_status_and_text_and_pages()
    {
        var project = await _client.CreateProjectAsync("Search");
        await _client.CreateTaskAsync(project.Id, "Alpha report", TaskItemStatus.Done);
        await _client.CreateTaskAsync(project.Id, "Beta report");
        await _client.CreateTaskAsync(project.Id, "Gamma report");
        await _client.CreateTaskAsync(project.Id, "Unrelated");

        var byText = await (await _client.GetAsync($"/api/tasks?projectId={project.Id}&search=REPORT&pageSize=2"))
            .ReadAsync<PagedResult<TaskDto>>();
        byText.TotalCount.Should().Be(3);   // case-insensitive match
        byText.Items.Should().HaveCount(2); // paged
        byText.TotalPages.Should().Be(2);

        var done = await (await _client.GetAsync($"/api/tasks?projectId={project.Id}&status=Done"))
            .ReadAsync<PagedResult<TaskDto>>();
        done.Items.Should().ContainSingle().Which.Title.Should().Be("Alpha report");
    }

    [Fact]
    public async Task Search_text_with_like_wildcards_is_matched_literally()
    {
        var project = await _client.CreateProjectAsync("Wildcards");
        await _client.CreateTaskAsync(project.Id, "Reach 100% coverage");
        await _client.CreateTaskAsync(project.Id, "Reach 100 users");

        var result = await (await _client.GetAsync($"/api/tasks?projectId={project.Id}&search=100%25"))
            .ReadAsync<PagedResult<TaskDto>>();

        result.Items.Should().ContainSingle().Which.Title.Should().Be("Reach 100% coverage");
    }

    [Fact]
    public async Task Creating_a_task_for_a_missing_project_returns_400_on_ProjectId()
    {
        var response = await _client.PostAsJsonAsync("/api/tasks",
            new CreateTaskRequest(424242, "Orphan", null, TaskItemStatus.ToDo, TaskPriority.Low, null), ApiClientExtensions.Json);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.ReadAsync<ValidationProblemDetails>()).Errors.Should().ContainKey("ProjectId");
    }

    [Fact]
    public async Task Invalid_page_size_returns_400()
    {
        (await _client.GetAsync("/api/tasks?pageSize=1000")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Health_endpoint_reports_healthy()
    {
        (await _client.GetStringAsync("/health")).Should().Be("Healthy");
    }
}
