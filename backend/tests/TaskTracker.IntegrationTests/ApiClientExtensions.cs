using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Application.Dtos;
using TaskTracker.Domain.Enums;

namespace TaskTracker.IntegrationTests;

internal static class ApiClientExtensions
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    public static async Task<ProjectDto> CreateProjectAsync(this HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/projects",
            new CreateProjectRequest(name, "Created by a test", new DateOnly(2026, 1, 1), new DateOnly(2026, 6, 30)), Json);
        response.EnsureSuccessStatusCode();
        return await response.ReadAsync<ProjectDto>();
    }

    public static async Task<TaskDto> CreateTaskAsync(this HttpClient client, int projectId, string title,
        TaskItemStatus status = TaskItemStatus.ToDo, TaskPriority priority = TaskPriority.Medium)
    {
        var response = await client.PostAsJsonAsync("/api/tasks",
            new CreateTaskRequest(projectId, title, null, status, priority, null), Json);
        response.EnsureSuccessStatusCode();
        return await response.ReadAsync<TaskDto>();
    }
}
