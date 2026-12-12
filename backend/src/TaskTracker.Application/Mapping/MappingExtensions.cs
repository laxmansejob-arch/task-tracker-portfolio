using TaskTracker.Application.Abstractions;
using TaskTracker.Application.Dtos;
using TaskTracker.Domain.Entities;

namespace TaskTracker.Application.Mapping;

/// <summary>
/// Hand-written entity → DTO mapping. Explicit code instead of AutoMapper keeps
/// every field visible and easy to step through.
/// </summary>
public static class MappingExtensions
{
    public static ProjectDto ToDto(this ProjectWithCounts row)
    {
        var p = row.Project;
        var percent = row.TotalTasks == 0 ? 0 : (int)Math.Round(100.0 * row.CompletedTasks / row.TotalTasks);
        return new ProjectDto(p.Id, p.Name, p.Description, p.StartDate, p.DueDate,
            row.TotalTasks, row.CompletedTasks, percent, p.CreatedAtUtc, p.UpdatedAtUtc);
    }

    public static TaskDto ToDto(this TaskItem t, DateOnly today) => new(
        t.Id, t.ProjectId, t.Project?.Name ?? string.Empty, t.Title, t.Description,
        t.Status, t.Priority, t.DueDate, t.CompletedAtUtc, t.IsOverdue(today),
        t.CreatedAtUtc, t.UpdatedAtUtc);
}
