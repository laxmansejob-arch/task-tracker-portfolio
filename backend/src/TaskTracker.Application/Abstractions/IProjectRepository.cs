using TaskTracker.Domain.Entities;

namespace TaskTracker.Application.Abstractions;

/// <summary>Data access for projects. Implemented in Infrastructure with EF Core.</summary>
public interface IProjectRepository
{
    Task<IReadOnlyList<ProjectWithCounts>> GetAllWithCountsAsync(CancellationToken ct = default);
    Task<ProjectWithCounts?> GetWithCountsAsync(int id, CancellationToken ct = default);
    Task<Project?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<bool> ExistsAsync(int id, CancellationToken ct = default);
    Task<bool> NameExistsAsync(string name, int? excludeId = null, CancellationToken ct = default);
    void Add(Project project);
    void Remove(Project project);
}

/// <summary>A project plus task counts, computed in SQL rather than by loading every task.</summary>
public sealed record ProjectWithCounts(Project Project, int TotalTasks, int CompletedTasks);
