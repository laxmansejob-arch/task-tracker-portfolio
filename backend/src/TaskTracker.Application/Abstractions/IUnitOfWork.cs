namespace TaskTracker.Application.Abstractions;

/// <summary>
/// Commits all changes tracked by the repositories in one transaction.
/// Repositories only stage changes; services decide when to save.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
