using Microsoft.EntityFrameworkCore;
using TaskTracker.Application.Abstractions;
using TaskTracker.Domain.Entities;
using TaskTracker.Domain.Enums;
using TaskTracker.Infrastructure.Persistence;

namespace TaskTracker.Infrastructure.Repositories;

public sealed class ProjectRepository(AppDbContext db) : IProjectRepository
{
    public async Task<IReadOnlyList<ProjectWithCounts>> GetAllWithCountsAsync(CancellationToken ct = default) =>
        await WithCounts(db.Projects.AsNoTracking().OrderBy(p => p.Name)).ToListAsync(ct);

    public Task<ProjectWithCounts?> GetWithCountsAsync(int id, CancellationToken ct = default) =>
        WithCounts(db.Projects.AsNoTracking().Where(p => p.Id == id)).FirstOrDefaultAsync(ct);

    public Task<Project?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Projects.FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<bool> ExistsAsync(int id, CancellationToken ct = default) =>
        db.Projects.AnyAsync(p => p.Id == id, ct);

    public Task<bool> NameExistsAsync(string name, int? excludeId = null, CancellationToken ct = default) =>
        db.Projects.AnyAsync(p => p.Name == name && (excludeId == null || p.Id != excludeId), ct);

    public void Add(Project project) => db.Projects.Add(project);

    public void Remove(Project project) => db.Projects.Remove(project);

    /// <summary>Counts are computed by SQL subqueries; task rows are never loaded.</summary>
    private static IQueryable<ProjectWithCounts> WithCounts(IQueryable<Project> query) =>
        query.Select(p => new ProjectWithCounts(
            p,
            p.Tasks.Count(),
            p.Tasks.Count(t => t.Status == TaskItemStatus.Done)));
}
