namespace TaskTracker.Application.Dtos;

public sealed record ProjectDto(
    int Id,
    string Name,
    string? Description,
    DateOnly StartDate,
    DateOnly? DueDate,
    int TotalTasks,
    int CompletedTasks,
    int PercentComplete,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record CreateProjectRequest(
    string Name,
    string? Description,
    DateOnly StartDate,
    DateOnly? DueDate);

public sealed record UpdateProjectRequest(
    string Name,
    string? Description,
    DateOnly StartDate,
    DateOnly? DueDate);
