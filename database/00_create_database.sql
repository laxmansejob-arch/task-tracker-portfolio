/* 00 - Create the TaskTracker database (SQL Server 2019+).
   Run order: 00 -> 01 -> 02 -> 03. Every script is safe to re-run. */
IF DB_ID(N'TaskTracker') IS NULL
BEGIN
    CREATE DATABASE TaskTracker;
END;
GO
