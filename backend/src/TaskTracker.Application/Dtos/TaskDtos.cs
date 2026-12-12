using TaskTracker.Domain.Enums;

namespace TaskTracker.Application.Dtos;

public sealed record TaskDto(
    int Id,
    int ProjectId,
    string ProjectName,
    string Title,
    string? Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    DateOnly? DueDate,
    DateTime? CompletedAtUtc,
    bool IsOverdue,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record CreateTaskRequest(
    int ProjectId,
    string Title,
    string? Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    DateOnly? DueDate);

public sealed record UpdateTaskRequest(
    int ProjectId,
    string Title,
    string? Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    DateOnly? DueDate);

public sealed record UpdateTaskStatusRequest(TaskItemStatus Status);

/// <summary>Filters and paging for GET /api/tasks. Every filter is optional.</summary>
public sealed record TaskQuery
{
    public int? ProjectId { get; init; }
    public TaskItemStatus? Status { get; init; }
    public TaskPriority? Priority { get; init; }
    public string? Search { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
