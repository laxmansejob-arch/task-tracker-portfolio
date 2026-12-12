using FluentAssertions;
using TaskTracker.Domain.Entities;
using TaskTracker.Domain.Enums;

namespace TaskTracker.UnitTests.Domain;

public class TaskItemTests
{
    private static readonly DateTime Now = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void SetStatus_to_done_records_completion_time()
    {
        var task = new TaskItem();

        task.SetStatus(TaskItemStatus.Done, Now);

        task.Status.Should().Be(TaskItemStatus.Done);
        task.CompletedAtUtc.Should().Be(Now);
    }

    [Fact]
    public void Reopening_a_done_task_clears_completion_time()
    {
        var task = new TaskItem();
        task.SetStatus(TaskItemStatus.Done, Now);

        task.SetStatus(TaskItemStatus.InProgress, Now.AddHours(1));

        task.CompletedAtUtc.Should().BeNull();
    }

    [Fact]
    public void Setting_the_same_status_keeps_the_original_completion_time()
    {
        var task = new TaskItem();
        task.SetStatus(TaskItemStatus.Done, Now);

        task.SetStatus(TaskItemStatus.Done, Now.AddDays(3));

        task.CompletedAtUtc.Should().Be(Now);
    }

    [Theory]
    [InlineData(TaskItemStatus.ToDo, -1, true)]     // past due and open
    [InlineData(TaskItemStatus.InProgress, 0, false)] // due today is not overdue
    [InlineData(TaskItemStatus.Done, -10, false)]  // done tasks are never overdue
    public void IsOverdue_depends_on_due_date_and_status(TaskItemStatus status, int dueInDays, bool expected)
    {
        var today = DateOnly.FromDateTime(Now);
        var task = new TaskItem { DueDate = today.AddDays(dueInDays) };
        task.SetStatus(status, Now);

        task.IsOverdue(today).Should().Be(expected);
    }

    [Fact]
    public void Task_without_due_date_is_never_overdue()
    {
        new TaskItem().IsOverdue(DateOnly.FromDateTime(Now)).Should().BeFalse();
    }
}
