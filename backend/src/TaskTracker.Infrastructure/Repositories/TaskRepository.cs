using Microsoft.EntityFrameworkCore;
using TaskTracker.Application.Abstractions;
using TaskTracker.Application.Dtos;
using TaskTracker.Domain.Entities;
using TaskTracker.Domain.Enums;
using TaskTracker.Infrastructure.Persistence;

namespace TaskTracker.Infrastructure.Repositories;

public sealed class TaskRepository(AppDbContext db) : ITaskRepository
{
    public async Task<(IReadOnlyList<TaskItem> Items, int TotalCount)> SearchAsync(TaskQuery query, CancellationToken ct = default)
    {
        IQueryable<TaskItem> tasks = db.Tasks.AsNoTracking().Include(t => t.Project);

        if (query.ProjectId is { } projectId) tasks = tasks.Where(t => t.ProjectId == projectId);
        if (query.Status is { } status) tasks = tasks.Where(t => t.Status == status);
        if (query.Priority is { } priority) tasks = tasks.Where(t => t.Priority == priority);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{EscapeLike(query.Search.Trim())}%";
            tasks = tasks.Where(t => EF.Functions.Like(t.Title, pattern, "\\"));
        }

        var total = await tasks.CountAsync(ct);

        // Open work first, then by due date (no date last), then highest priority.
        // Priority is stored as text, so it is ranked with an explicit CASE.
        var items = await tasks
            .OrderBy(t => t.Status == TaskItemStatus.Done)
            .ThenBy(t => t.DueDate == null)
            .ThenBy(t => t.DueDate)
            .ThenByDescending(t => t.Priority == TaskPriority.High ? 2 : t.Priority == TaskPriority.Medium ? 1 : 0)
            .ThenBy(t => t.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<TaskItem?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Tasks.Include(t => t.Project).FirstOrDefaultAsync(t => t.Id == id, ct);

    public void Add(TaskItem task) => db.Tasks.Add(task);

    public void Remove(TaskItem task) => db.Tasks.Remove(task);

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[");
}
