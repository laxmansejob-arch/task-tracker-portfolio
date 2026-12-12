namespace TaskTracker.Domain.Entities;

/// <summary>Fields every table shares. Timestamps are set by the DbContext on save.</summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
