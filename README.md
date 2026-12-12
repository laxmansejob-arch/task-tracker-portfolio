# TaskTracker: full-stack project & task tracker

A small but complete line-of-business app: an **ASP.NET Core 10 Web API** using clean architecture, an **accessible Angular 22 front end**, and **SSRS reports**, all over one SQL Server database.

![Projects page](docs/screenshots/projects.png)

| Part | What it shows | README |
|---|---|---|
| **Backend** | Layered architecture, repository + unit of work, DI, DTOs, FluentValidation, global ProblemDetails errors, EF Core + migrations, Swagger, 47 xUnit tests | [backend/README.md](backend/README.md) |
| **Frontend** | Standalone components, signals, reactive forms, lazy routes, HttpClient services, WCAG 2.2 AA, responsive SCSS, 22 unit tests, axe scans with 0 violations | [frontend/README.md](frontend/README.md) |
| **Reports** | SSRS summary, parameterized and drill-down reports over stored procedures; SQL scripts to create and seed the database | [reports/README.md](reports/README.md) |

## Architecture

```mermaid
flowchart LR
    user([User / browser]) --> ui["Angular 22 SPA<br/>components · signals · services"]
    ui -- "HTTP / JSON<br/>/api/projects, /api/tasks" --> api
    subgraph api ["ASP.NET Core 10 Web API"]
        direction TB
        ctl[Api<br/>controllers, error handler] --> app[Application<br/>services, DTOs, validators]
        app --> dom[Domain<br/>entities, rules]
        inf[Infrastructure<br/>EF Core, repositories] --> app
    end
    inf -- EF Core --> db[(SQL Server<br/>dbo.Projects, dbo.Tasks)]
    ssrs["SSRS reports (.rdl)"] -- "stored procedures<br/>rpt schema" --> db
    lead([Team lead]) --> ssrs
```

## Repository layout

```
task-tracker-portfolio/
├── backend/            ASP.NET Core solution (Api, Application, Domain, Infrastructure + 2 test projects)
├── frontend/           Angular app (task-tracker-ui/)
├── database/           00-03 SQL scripts: create DB, schema (from EF migrations), seed, reporting procs
├── reports/            SSRS project: 3 .rdl reports + shared data source
├── docs/screenshots/   Images used in the READMEs
└── docker-compose.yml  SQL Server 2022 for local development
```

## Quick start

Prerequisites: .NET 10 SDK and Node.js 24.15+ LTS (or 22.22+). Docker is only needed for the SQL Server option.

**Option A, no database install (SQLite demo mode).** Fastest way to see the app:

```bash
cd backend && dotnet run --project src/TaskTracker.Api --launch-profile demo-sqlite   # API on http://localhost:5080
cd frontend/task-tracker-ui && npm install && npm start                               # UI on http://localhost:4200
```

**Option B, SQL Server (the real target).**

```bash
docker compose up -d                                    # SQL Server 2022 on localhost:1433
cd backend && dotnet run --project src/TaskTracker.Api  # applies EF migrations and seeds demo data
cd frontend/task-tracker-ui && npm install && npm start
```

Swagger UI: <http://localhost:5080/swagger>. For the reports, see [reports/README.md](reports/README.md).

## Tests

```bash
cd backend && dotnet test                                   # 32 unit + 15 integration tests
cd frontend/task-tracker-ui && npx ng test --watch=false    # 22 unit tests (Vitest)
```

## Talking points (the 60-second version)

1. **Dependencies point inward.** Domain has no dependencies. Application defines interfaces (`IProjectRepository`, `IUnitOfWork`). Infrastructure implements them with EF Core. The Api layer only wires things up, so business logic can be unit tested without a database.
2. **One error contract.** Services throw `ValidationException`, `NotFoundException` or `ConflictException`, and one `IExceptionHandler` turns them into RFC 9457 ProblemDetails (400/404/409). The Angular form maps those field errors back onto the matching inputs.
3. **Validation runs on both sides.** FluentValidation on the server is the source of truth. Angular validators repeat it for instant feedback.
4. **Accessibility is built in.** There's a skip link, page titles per route, focus moves to the `<h1>` on navigation, an error summary plus `aria-describedby` errors, native `<dialog>`, status shown as text and not only color, and every color pair is checked against AA contrast. The automated axe scans report 0 violations.
5. **Reports use their own layer.** SSRS calls stored procedures in an `rpt` schema, not tables, so report queries can be tuned and permissioned separately from the app.
