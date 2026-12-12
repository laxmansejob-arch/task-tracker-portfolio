/* 03 - Reporting layer used by the SSRS reports in /reports.
   Reports call stored procedures in a separate "rpt" schema instead of embedding SQL,
   so queries can be tuned and secured (GRANT EXECUTE ON SCHEMA::rpt) without editing .rdl files. */
USE TaskTracker;
GO

IF SCHEMA_ID(N'rpt') IS NULL EXEC (N'CREATE SCHEMA rpt AUTHORIZATION dbo;');
GO

/* One row per task with the derived columns every report needs. */
CREATE OR ALTER VIEW rpt.vw_TaskDetails
AS
SELECT
    t.Id                AS TaskId,
    t.Title,
    t.Status,
    CASE t.Status WHEN N'ToDo' THEN N'To do' WHEN N'InProgress' THEN N'In progress' ELSE t.Status END AS StatusLabel,
    CASE t.Status WHEN N'ToDo' THEN 1 WHEN N'InProgress' THEN 2 WHEN N'Done' THEN 3 END              AS StatusSort,
    t.Priority,
    CASE t.Priority WHEN N'High' THEN 1 WHEN N'Medium' THEN 2 WHEN N'Low' THEN 3 END                 AS PrioritySort,
    t.DueDate,
    t.CompletedAtUtc,
    t.CreatedAtUtc,
    p.Id                AS ProjectId,
    p.Name              AS ProjectName,
    p.StartDate         AS ProjectStartDate,
    p.DueDate           AS ProjectDueDate,
    CAST(CASE WHEN t.Status <> N'Done' AND t.DueDate < CAST(SYSUTCDATETIME() AS date) THEN 1 ELSE 0 END AS bit) AS IsOverdue,
    CASE WHEN t.Status <> N'Done' AND t.DueDate < CAST(SYSUTCDATETIME() AS date)
         THEN DATEDIFF(DAY, t.DueDate, CAST(SYSUTCDATETIME() AS date)) END                           AS DaysOverdue
FROM dbo.Tasks AS t
JOIN dbo.Projects AS p ON p.Id = t.ProjectId;
GO

/* Report 1 - Project Summary: one row per project with counts and completion. */
CREATE OR ALTER PROCEDURE rpt.usp_ProjectSummary
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        p.Id   AS ProjectId,
        p.Name AS ProjectName,
        p.StartDate,
        p.DueDate,
        COUNT(t.TaskId)                                                   AS TotalTasks,
        SUM(CASE WHEN t.Status = N'ToDo'       THEN 1 ELSE 0 END)         AS ToDoTasks,
        SUM(CASE WHEN t.Status = N'InProgress' THEN 1 ELSE 0 END)         AS InProgressTasks,
        SUM(CASE WHEN t.Status = N'Done'       THEN 1 ELSE 0 END)         AS DoneTasks,
        SUM(CASE WHEN t.IsOverdue = 1          THEN 1 ELSE 0 END)         AS OverdueTasks,
        SUM(CASE WHEN t.Priority = N'High' AND t.Status <> N'Done' THEN 1 ELSE 0 END) AS OpenHighPriorityTasks,
        CAST(CASE WHEN COUNT(t.TaskId) = 0 THEN 0
                  ELSE 1.0 * SUM(CASE WHEN t.Status = N'Done' THEN 1 ELSE 0 END) / COUNT(t.TaskId)
             END AS decimal(5, 4))                                        AS PercentComplete
    FROM dbo.Projects AS p
    LEFT JOIN rpt.vw_TaskDetails AS t ON t.ProjectId = p.Id
    GROUP BY p.Id, p.Name, p.StartDate, p.DueDate
    ORDER BY p.Name;
END;
GO

/* Report 2 - Tasks by Status (parameterized). NULL for any parameter means "all". */
CREATE OR ALTER PROCEDURE rpt.usp_TasksByStatus
    @ProjectId   int           = NULL,
    @Status      nvarchar(20)  = NULL,
    @DueFrom     date          = NULL,
    @DueTo       date          = NULL,
    @OverdueOnly bit           = 0
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        TaskId, Title, Status, StatusLabel, StatusSort, Priority, PrioritySort,
        DueDate, CompletedAtUtc, ProjectId, ProjectName, IsOverdue, DaysOverdue
    FROM rpt.vw_TaskDetails
    WHERE (@ProjectId IS NULL OR ProjectId = @ProjectId)
      AND (@Status    IS NULL OR Status    = @Status)
      AND (@DueFrom   IS NULL OR DueDate  >= @DueFrom)
      AND (@DueTo     IS NULL OR DueDate  <= @DueTo)
      AND (@OverdueOnly = 0 OR IsOverdue = 1)
    ORDER BY StatusSort, ProjectName, PrioritySort, DueDate
    OPTION (RECOMPILE); -- optional-parameter ("catch-all") query: get a plan per parameter set
END;
GO

/* Report 3 - Project Drill-down: every task, grouped in the report by project then status. */
CREATE OR ALTER PROCEDURE rpt.usp_ProjectDrillDown
    @ProjectId int = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        ProjectId, ProjectName, ProjectStartDate, ProjectDueDate,
        Status, StatusLabel, StatusSort,
        TaskId, Title, Priority, PrioritySort, DueDate, CompletedAtUtc, IsOverdue, DaysOverdue
    FROM rpt.vw_TaskDetails
    WHERE (@ProjectId IS NULL OR ProjectId = @ProjectId)
    ORDER BY ProjectName, StatusSort, PrioritySort, DueDate
    OPTION (RECOMPILE);
END;
GO

/* Parameter lists (available values) for the report drop-downs. NULL row = "(All)". */
CREATE OR ALTER PROCEDURE rpt.usp_ProjectLookup
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(NULL AS int) AS ProjectId, N'(All projects)' AS ProjectName, 0 AS SortOrder
    UNION ALL
    SELECT Id, Name, 1 FROM dbo.Projects
    ORDER BY SortOrder, ProjectName;
END;
GO

CREATE OR ALTER PROCEDURE rpt.usp_StatusLookup
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Status, StatusLabel
    FROM (VALUES (CAST(NULL AS nvarchar(20)), N'(Any status)', 0),
                 (N'ToDo',       N'To do',       1),
                 (N'InProgress', N'In progress', 2),
                 (N'Done',       N'Done',        3)) AS s (Status, StatusLabel, SortOrder)
    ORDER BY SortOrder;
END;
GO

/* Least-privilege login for the SSRS data source (password set by the DBA, not stored here):
   CREATE LOGIN TaskTrackerReports WITH PASSWORD = '<set me>';
   CREATE USER TaskTrackerReports FOR LOGIN TaskTrackerReports;
   GRANT EXECUTE ON SCHEMA::rpt TO TaskTrackerReports;
   GRANT SELECT  ON SCHEMA::rpt TO TaskTrackerReports; */
