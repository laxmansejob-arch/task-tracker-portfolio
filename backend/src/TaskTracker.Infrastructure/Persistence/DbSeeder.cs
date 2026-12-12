using Microsoft.EntityFrameworkCore;
using TaskTracker.Domain.Entities;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Infrastructure.Persistence;

/// <summary>
/// Adds demo data to an empty database so the UI has something to show.
/// The same data set exists as T-SQL in database/02_seed_data.sql for SQL Server and SSRS.
/// Dates are relative to today so "overdue" and "due soon" always look realistic.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, TimeProvider clock, CancellationToken ct = default)
    {
        if (await db.Projects.AnyAsync(ct)) return;

        var now = clock.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);
        DateOnly D(int days) => today.AddDays(days);

        Project P(string name, string description, int start, int? due) =>
            new() { Name = name, Description = description, StartDate = D(start), DueDate = due is { } d ? D(d) : null };

        var website = P("Website Redesign", "Refresh the marketing site with an accessible, responsive design.", -45, 20);
        var mobile = P("Mobile App Launch", "Ship version 1.0 of the iOS and Android apps.", -30, 45);
        var migration = P("Cloud Migration", "Move on-premises services to managed cloud hosting.", -90, -5);
        var onboarding = P("Customer Onboarding", "Shorten time-to-value for new customers.", -10, 60);
        var reporting = P("Internal Reporting", "Self-service SSRS reports for team leads.", -60, null);

        db.Projects.AddRange(website, mobile, migration, onboarding, reporting);

        void T(Project p, string title, TaskItemStatus status, TaskPriority priority, int? due, int? completedDaysAgo = null)
        {
            var task = new TaskItem { Project = p, Title = title, Priority = priority, DueDate = due is { } d ? D(d) : null };
            task.SetStatus(status, now.AddDays(-(completedDaysAgo ?? 0)));
            db.Tasks.Add(task);
        }

        T(website, "Audit current site for WCAG 2.2 issues", TaskItemStatus.Done, TaskPriority.High, -30, 32);
        T(website, "Create design system tokens", TaskItemStatus.Done, TaskPriority.Medium, -20, 22);
        T(website, "Build responsive navigation", TaskItemStatus.InProgress, TaskPriority.High, 3);
        T(website, "Rewrite home page copy", TaskItemStatus.InProgress, TaskPriority.Medium, -2);
        T(website, "Set up redirects for old URLs", TaskItemStatus.ToDo, TaskPriority.Low, 15);
        T(website, "Run usability test with 5 users", TaskItemStatus.ToDo, TaskPriority.Medium, 18);

        T(mobile, "Finalize app store listing", TaskItemStatus.ToDo, TaskPriority.Medium, 30);
        T(mobile, "Implement push notifications", TaskItemStatus.InProgress, TaskPriority.High, 10);
        T(mobile, "Fix login crash on Android 14", TaskItemStatus.ToDo, TaskPriority.High, -1);
        T(mobile, "Add offline mode for task list", TaskItemStatus.ToDo, TaskPriority.Medium, 35);
        T(mobile, "Beta test with internal users", TaskItemStatus.Done, TaskPriority.Medium, -7, 6);

        T(migration, "Inventory on-prem services", TaskItemStatus.Done, TaskPriority.High, -80, 82);
        T(migration, "Migrate SQL Server databases", TaskItemStatus.Done, TaskPriority.High, -40, 41);
        T(migration, "Move file shares to blob storage", TaskItemStatus.Done, TaskPriority.Medium, -25, 20);
        T(migration, "Decommission old VMs", TaskItemStatus.InProgress, TaskPriority.Medium, -5);
        T(migration, "Update runbooks", TaskItemStatus.ToDo, TaskPriority.Low, -3);

        T(onboarding, "Map current onboarding journey", TaskItemStatus.Done, TaskPriority.Medium, -5, 4);
        T(onboarding, "Draft welcome email sequence", TaskItemStatus.InProgress, TaskPriority.Medium, 7);
        T(onboarding, "Build in-app checklist", TaskItemStatus.ToDo, TaskPriority.High, 25);
        T(onboarding, "Record product walkthrough video", TaskItemStatus.ToDo, TaskPriority.Low, null);

        T(reporting, "Gather report requirements", TaskItemStatus.Done, TaskPriority.High, -50, 52);
        T(reporting, "Build project summary report", TaskItemStatus.Done, TaskPriority.High, -30, 28);
        T(reporting, "Build tasks-by-status report", TaskItemStatus.Done, TaskPriority.Medium, -15, 14);
        T(reporting, "Build drill-down report", TaskItemStatus.InProgress, TaskPriority.Medium, 5);
        T(reporting, "Schedule weekly email subscription", TaskItemStatus.ToDo, TaskPriority.Low, null);

        await db.SaveChangesAsync(ct);
    }
}
