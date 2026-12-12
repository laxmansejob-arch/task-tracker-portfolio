# TaskTracker Reports (SSRS) and database scripts

Three SQL Server Reporting Services reports over the same `TaskTracker` database the API uses, plus the SQL scripts that create and seed it.

| Report | Type | What it shows |
|---|---|---|
| [ProjectSummary.rdl](ProjectSummary.rdl) | **Summary** | KPI tiles (projects, tasks, % complete, overdue) and one row per project: counts by status, overdue, open high-priority, % complete, plus a totals row. Each project name **drills through** to the drill-down report for that project. |
| [TasksByStatus.rdl](TasksByStatus.rdl) | **Parameterized** | Task list filtered by **Project**, **Status**, **Due from/to** and **Overdue only**. Drop-downs are filled from lookup procedures, the subtitle echoes the chosen filters, and an empty result shows "No tasks match the selected filters." |
| [ProjectDrillDown.rdl](ProjectDrillDown.rdl) | **Drill-down** | Project rows (progress "3 of 5 done (60%)", overdue count) expand with **+/−** into status groups ("In progress (2)"), which expand into tasks. Includes a document map of projects and an optional Project parameter. |

## Architecture

```mermaid
flowchart LR
    subgraph SSRS["Report Server / Power BI Report Server"]
        R1[ProjectSummary.rdl] -- drill-through<br/>ProjectId --> R3[ProjectDrillDown.rdl]
        R2[TasksByStatus.rdl]
        DS[(Shared data source<br/>TaskTrackerDS)]
        R1 & R2 & R3 --> DS
    end
    DS --> P
    subgraph DB["SQL Server · TaskTracker"]
        P["rpt schema<br/>usp_ProjectSummary · usp_TasksByStatus<br/>usp_ProjectDrillDown · usp_ProjectLookup · usp_StatusLookup"]
        V[rpt.vw_TaskDetails<br/>labels · sort keys · IsOverdue · DaysOverdue]
        T[(dbo.Projects · dbo.Tasks)]
        P --> V --> T
    end
    API[TaskTracker API<br/>EF Core] --> T
```

**Why stored procedures in an `rpt` schema?** The reports never query tables directly:
- Report SQL can be tuned or fixed without editing and redeploying `.rdl` files.
- Security is one line: `GRANT EXECUTE ON SCHEMA::rpt` to a read-only report login (see the end of `03_reporting_objects.sql`).
- Labels, sort keys and the overdue rule live in one view (`rpt.vw_TaskDetails`), so all three reports agree with each other and with the API's `IsOverdue`.
- The optional-filter procedures use `OPTION (RECOMPILE)` so each parameter combination gets a suitable plan.

## Database scripts ([../database](../database))

| Script | Purpose |
|---|---|
| `00_create_database.sql` | Creates the `TaskTracker` database if it doesn't exist |
| `01_create_schema.sql` | Tables, keys, indexes. **Generated** from the EF Core migrations (`dotnet ef migrations script --idempotent`), so the API and the reports always share one schema |
| `02_seed_data.sql` | 5 projects and 25 tasks with dates relative to today, so overdue items always exist. The same data as the API's C# seeder; skipped if data already exists |
| `03_reporting_objects.sql` | `rpt` schema: the view, the three report procedures and two parameter lookups |

All scripts can be re-run safely.

## Set up and run

**1. Database.** Use any SQL Server 2019+ instance, for example the container in the repo root:

```bash
docker compose up -d
for f in 00_create_database 01_create_schema 02_seed_data 03_reporting_objects; do
  docker exec tasktracker-sql /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P 'TaskTracker_Dev_123!' -C -b -i /scripts/$f.sql
done
```

On Windows with a local instance: `sqlcmd -S localhost -E -b -i database\00_create_database.sql` (and so on, in order). If you already ran the API against this database, scripts 01 and 02 detect that and skip their work.

**2. Open the project.** Install Visual Studio 2022 with the **Microsoft Reporting Services Projects** extension and open `TaskTracker.Reports.rptproj`, or open any `.rdl` file directly in **Report Builder**. Point `TaskTrackerDS` at your server: the default is `localhost`, Windows authentication. For the Docker container, switch to SQL Server authentication, or better, use the least-privilege login from `03_reporting_objects.sql`.

**3. Preview or deploy.** Use the Preview tab in Visual Studio, or set `TargetServerURL` in the project properties (default `http://localhost/ReportServer`) and choose **Deploy**. Reports go to `/TaskTracker`, the data source to `/TaskTracker/Data Sources`.

Reports target the **RDL 2016 schema**, so they work on SSRS 2016–2022 and Power BI Report Server.

## Accessibility notes

SSRS 2016+ renders reports as HTML5 in the web portal, so the same principles as the app apply where the designer allows:

- **Not color alone.** Overdue values are words ("3 days", "2 overdue") as well as red bold text. High priority is the word "High" in bold red. Status is always a text label.
- **Contrast.** The same palette as the web app: white on `#1D4ED8` headers is 6.7:1, red `#B91C1C` on white is 6.5:1, body text `#111827` is 17.7:1. Zebra striping (`#F5F7FB`) keeps text above 16:1.
- **Readable structure.** Column headers repeat on every page, totals rows are labelled "Total", and every table has a no-data message instead of a blank page.
- **Navigation.** The drill-down toggles are standard SSRS toggle images, which are keyboard-operable in the HTML viewer, and they carry tooltips ("Expand or collapse Cloud Migration"). The drill-down also has a **document map** for jumping to a project. The drill-through link has a tooltip naming its target.
- **Parameters** have plain-language prompts ("Due from", "Overdue only") and "(All projects)" / "(Any status)" choices instead of NULL check boxes.
- **Fonts and sizes.** Segoe UI 10pt for body text, at least 8pt for footnotes.
- **Exports.** For PDF/Word handouts, export from the HTML viewer and check the output; SSRS's PDF tagging is limited, so give an HTML link where screen reader access matters.

## How this was verified, and what wasn't

The work was done on macOS, where SSRS can't run and no SQL Server instance was available, so:

- **Done:** All four SQL scripts parse with **0 errors** using Microsoft's T-SQL parser (`Microsoft.SqlServer.TransactSql.ScriptDom`, SQL Server 2022 grammar). The seed script holds exactly the same 25 tasks as the API's C# seeder (checked by script). All three `.rdl` files are well-formed XML and pass a structural lint: every dataset field is returned by its stored procedure, every `Fields!`/`Parameters!` reference resolves, textbox names are unique, tablix rows and cells match the row/column hierarchies, toggle items exist, and drill-through targets and parameters exist. The lint was itself checked by breaking a field and a toggle name, and it caught both.
- **Not yet done:** Running the scripts on a live SQL Server and rendering the reports in Report Builder or SSRS. Do this before showing the reports, and add screenshots below.

## Screenshots

_To add after the first deployment:_ `docs/screenshots/report-summary.png`, `report-tasks-by-status.png` (with parameters showing) and `report-drilldown.png` (one project expanded).
