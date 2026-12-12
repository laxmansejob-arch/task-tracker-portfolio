/* 02 - Demo data: 5 projects and 25 tasks.
   Mirrors backend/src/TaskTracker.Infrastructure/Persistence/DbSeeder.cs.
   Dates are relative to today so "overdue" and "due soon" always look realistic.
   Does nothing if the Projects table already has rows. */
USE TaskTracker;
GO

SET NOCOUNT ON;

IF EXISTS (SELECT 1 FROM dbo.Projects)
BEGIN
    PRINT 'Projects already exist - seed skipped.';
    RETURN;
END;

DECLARE @Now   datetime2 = SYSUTCDATETIME();
DECLARE @Today date      = CAST(@Now AS date);

BEGIN TRANSACTION;

INSERT INTO dbo.Projects (Name, Description, StartDate, DueDate, CreatedAtUtc, UpdatedAtUtc)
VALUES
    (N'Website Redesign',    N'Refresh the marketing site with an accessible, responsive design.', DATEADD(DAY, -45, @Today), DATEADD(DAY, 20, @Today), @Now, @Now),
    (N'Mobile App Launch',   N'Ship version 1.0 of the iOS and Android apps.',                     DATEADD(DAY, -30, @Today), DATEADD(DAY, 45, @Today), @Now, @Now),
    (N'Cloud Migration',     N'Move on-premises services to managed cloud hosting.',               DATEADD(DAY, -90, @Today), DATEADD(DAY, -5, @Today), @Now, @Now),
    (N'Customer Onboarding', N'Shorten time-to-value for new customers.',                          DATEADD(DAY, -10, @Today), DATEADD(DAY, 60, @Today), @Now, @Now),
    (N'Internal Reporting',  N'Self-service SSRS reports for team leads.',                         DATEADD(DAY, -60, @Today), NULL,                     @Now, @Now);

-- DueInDays / CompletedDaysAgo are offsets from today; NULL means "no date".
DECLARE @Tasks TABLE (
    ProjectName      nvarchar(100),
    Title            nvarchar(200),
    Status           nvarchar(20),
    Priority         nvarchar(20),
    DueInDays        int NULL,
    CompletedDaysAgo int NULL
);

INSERT INTO @Tasks (ProjectName, Title, Status, Priority, DueInDays, CompletedDaysAgo)
VALUES
    (N'Website Redesign',    N'Audit current site for WCAG 2.2 issues', N'Done',       N'High',   -30, 32),
    (N'Website Redesign',    N'Create design system tokens',            N'Done',       N'Medium', -20, 22),
    (N'Website Redesign',    N'Build responsive navigation',            N'InProgress', N'High',     3, NULL),
    (N'Website Redesign',    N'Rewrite home page copy',                 N'InProgress', N'Medium',  -2, NULL),
    (N'Website Redesign',    N'Set up redirects for old URLs',          N'ToDo',       N'Low',     15, NULL),
    (N'Website Redesign',    N'Run usability test with 5 users',        N'ToDo',       N'Medium',  18, NULL),

    (N'Mobile App Launch',   N'Finalize app store listing',             N'ToDo',       N'Medium',  30, NULL),
    (N'Mobile App Launch',   N'Implement push notifications',           N'InProgress', N'High',    10, NULL),
    (N'Mobile App Launch',   N'Fix login crash on Android 14',          N'ToDo',       N'High',    -1, NULL),
    (N'Mobile App Launch',   N'Add offline mode for task list',         N'ToDo',       N'Medium',  35, NULL),
    (N'Mobile App Launch',   N'Beta test with internal users',          N'Done',       N'Medium',  -7, 6),

    (N'Cloud Migration',     N'Inventory on-prem services',             N'Done',       N'High',   -80, 82),
    (N'Cloud Migration',     N'Migrate SQL Server databases',           N'Done',       N'High',   -40, 41),
    (N'Cloud Migration',     N'Move file shares to blob storage',       N'Done',       N'Medium', -25, 20),
    (N'Cloud Migration',     N'Decommission old VMs',                   N'InProgress', N'Medium',  -5, NULL),
    (N'Cloud Migration',     N'Update runbooks',                        N'ToDo',       N'Low',     -3, NULL),

    (N'Customer Onboarding', N'Map current onboarding journey',         N'Done',       N'Medium',  -5, 4),
    (N'Customer Onboarding', N'Draft welcome email sequence',           N'InProgress', N'Medium',   7, NULL),
    (N'Customer Onboarding', N'Build in-app checklist',                 N'ToDo',       N'High',    25, NULL),
    (N'Customer Onboarding', N'Record product walkthrough video',       N'ToDo',       N'Low',   NULL, NULL),

    (N'Internal Reporting',  N'Gather report requirements',             N'Done',       N'High',   -50, 52),
    (N'Internal Reporting',  N'Build project summary report',           N'Done',       N'High',   -30, 28),
    (N'Internal Reporting',  N'Build tasks-by-status report',           N'Done',       N'Medium', -15, 14),
    (N'Internal Reporting',  N'Build drill-down report',                N'InProgress', N'Medium',   5, NULL),
    (N'Internal Reporting',  N'Schedule weekly email subscription',     N'ToDo',       N'Low',   NULL, NULL);

INSERT INTO dbo.Tasks (ProjectId, Title, Description, Status, Priority, DueDate, CompletedAtUtc, CreatedAtUtc, UpdatedAtUtc)
SELECT
    p.Id,
    t.Title,
    NULL,
    t.Status,
    t.Priority,
    CASE WHEN t.DueInDays IS NULL THEN NULL ELSE DATEADD(DAY, t.DueInDays, @Today) END,
    CASE WHEN t.Status = N'Done' THEN DATEADD(DAY, -t.CompletedDaysAgo, @Now) END,
    @Now,
    @Now
FROM @Tasks AS t
JOIN dbo.Projects AS p ON p.Name = t.ProjectName;

COMMIT TRANSACTION;

PRINT CONCAT('Seeded ', (SELECT COUNT(*) FROM dbo.Projects), ' projects and ', (SELECT COUNT(*) FROM dbo.Tasks), ' tasks.');
GO
