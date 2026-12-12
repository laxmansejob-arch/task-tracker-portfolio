using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Application.Dtos;
using TaskTracker.Domain.Enums;

namespace TaskTracker.IntegrationTests;

public class ProjectsEndpointTests(TaskTrackerApiFactory factory) : IClassFixture<TaskTrackerApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Full_crud_round_trip()
    {
        // Create
        var created = await _client.CreateProjectAsync("CRUD project");
        created.Id.Should().BePositive();

        // Read
        var fetched = await (await _client.GetAsync($"/api/projects/{created.Id}")).ReadAsync<ProjectDto>();
        fetched.Name.Should().Be("CRUD project");

        // Update
        var update = new UpdateProjectRequest("CRUD project v2", "Updated", new(2026, 2, 1), null);
        var updateResponse = await _client.PutAsJsonAsync($"/api/projects/{created.Id}", update, ApiClientExtensions.Json);
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        (await updateResponse.ReadAsync<ProjectDto>()).Name.Should().Be("CRUD project v2");

        // Delete
        (await _client.DeleteAsync($"/api/projects/{created.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _client.GetAsync($"/api/projects/{created.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Post_returns_201_with_location_header()
    {
        var response = await _client.PostAsJsonAsync("/api/projects",
            new CreateProjectRequest("Located", null, new(2026, 1, 1), null), ApiClientExtensions.Json);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location!.ToString().Should().MatchRegex(@"/api/projects/\d+$");
    }

    [Fact]
    public async Task Invalid_project_returns_400_validation_problem_details()
    {
        var response = await _client.PostAsJsonAsync("/api/projects",
            new CreateProjectRequest("", null, new(2026, 5, 1), new(2026, 1, 1)), ApiClientExtensions.Json);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        problem.Errors.Keys.Should().Contain(["Name", "DueDate"]);
    }

    [Fact]
    public async Task Duplicate_name_returns_409()
    {
        await _client.CreateProjectAsync("Unique name");

        var response = await _client.PostAsJsonAsync("/api/projects",
            new CreateProjectRequest("Unique name", null, new(2026, 1, 1), null), ApiClientExtensions.Json);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Unknown_project_returns_404_problem_details()
    {
        var response = await _client.GetAsync("/api/projects/987654");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.ReadAsync<ProblemDetails>()).Detail.Should().Contain("987654");
    }

    [Fact]
    public async Task Project_list_includes_task_counts()
    {
        var project = await _client.CreateProjectAsync("Counted");
        await _client.CreateTaskAsync(project.Id, "Open task");
        await _client.CreateTaskAsync(project.Id, "Done task", TaskItemStatus.Done);

        var all = await (await _client.GetAsync("/api/projects")).ReadAsync<List<ProjectDto>>();

        var counted = all.Single(p => p.Id == project.Id);
        counted.TotalTasks.Should().Be(2);
        counted.CompletedTasks.Should().Be(1);
        counted.PercentComplete.Should().Be(50);
    }

    [Fact]
    public async Task Deleting_a_project_cascades_to_its_tasks()
    {
        var project = await _client.CreateProjectAsync("Cascade");
        var task = await _client.CreateTaskAsync(project.Id, "Goes away too");

        await _client.DeleteAsync($"/api/projects/{project.Id}");

        (await _client.GetAsync($"/api/tasks/{task.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
