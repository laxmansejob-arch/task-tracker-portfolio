namespace TaskTracker.Domain.Enums;

/// <summary>Workflow state of a task. Stored as text so SQL and reports read naturally.</summary>
public enum TaskItemStatus
{
    ToDo = 0,
    InProgress = 1,
    Done = 2
}
