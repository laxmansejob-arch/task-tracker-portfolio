using TaskTracker.Domain.Enums;

namespace TaskTracker.Domain.Entities;

/// <summary>
/// A unit of work inside a project. Named TaskItem to avoid clashing with System.Threading.Tasks.Task.
/// </summary>
public class TaskItem : BaseEntity
{
    public int ProjectId { get; set; }
    public Project? Project { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TaskItemStatus Status { get; private set; } = TaskItemStatus.ToDo;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public DateOnly? DueDate { get; set; }
    public DateTime? CompletedAtUtc { get; private set; }

    /// <summary>
    /// The one business rule in the domain: a task records when it was completed,
    /// and reopening it clears that timestamp.
    /// </summary>
    public void SetStatus(TaskItemStatus status, DateTime nowUtc)
    {
        if (status == Status) return;

        Status = status;
        CompletedAtUtc = status == TaskItemStatus.Done ? nowUtc : null;
    }

    public bool IsOverdue(DateOnly today) =>
        Status != TaskItemStatus.Done && DueDate is { } due && due < today;
}
