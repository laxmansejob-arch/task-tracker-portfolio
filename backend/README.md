# TaskTracker API (ASP.NET Core 10)

REST API for projects and tasks, built with a layered (clean) architecture. It has full CRUD, filtering and paging, validation, consistent error responses, OpenAPI docs and automated tests.

![Swagger UI](../docs/screenshots/swagger.png)

## Architecture

Dependencies point **inward**. The Domain layer knows nothing about EF Core, HTTP or the other layers.

```mermaid
flowchart TB
    subgraph Api["TaskTracker.Api (presentation)"]
        C[ProjectsController<br/>TasksController]
        H[GlobalExceptionHandler]
        P[Program.cs<br/>DI · Swagger · CORS · health]
    end
    subgraph App["TaskTracker.Application (use cases)"]
        S[ProjectService · TaskService]
        V[FluentValidation validators]
        D[DTOs + mapping]
        I[[IProjectRepository · ITaskRepository · IUnitOfWork]]
    end
    subgraph Dom["TaskTracker.Domain (core)"]
        E[Project · TaskItem<br/>TaskItemStatus · TaskPriority]
    end
    subgraph Inf["TaskTracker.Infrastructure (data)"]
        DB[AppDbContext<br/>implements IUnitOfWork]
        R[ProjectRepository · TaskRepository]
        M[EF Core migrations · DbSeeder]
    end
    Api --> App --> Dom
    Inf --> App
    Api -. "composition root only" .-> Inf
    R -.implements.-> I
    DB --> SQL[(SQL Server)]
```

### Request flow: `POST /api/tasks`

```mermaid
sequenceDiagram
    participant Client
    participant Ctl as TasksController
    participant Svc as TaskService
    participant Val as Validator
    participant Repo as TaskRepository
    participant UoW as AppDbContext (UoW)
    Client->>Ctl: POST /api/tasks (CreateTaskRequest)
    Ctl->>Svc: CreateAsync(request)
    Svc->>Val: ValidateAndThrowAsync
    Note over Val: invalid → ValidationException → 400 ProblemDetails
    Svc->>Repo: Add(TaskItem)
    Svc->>UoW: SaveChangesAsync (stamps CreatedAtUtc / UpdatedAtUtc)
    Svc-->>Ctl: TaskDto
    Ctl-->>Client: 201 Created + Location header
```

| Layer | Responsibility | Key files |
|---|---|---|
| **Domain** | Entities and the one business rule (completing a task stamps `CompletedAtUtc`; reopening clears it; `IsOverdue`) | [TaskItem.cs](src/TaskTracker.Domain/Entities/TaskItem.cs) |
| **Application** | Use cases, DTOs, validation, repository interfaces, mapping | [TaskService.cs](src/TaskTracker.Application/Services/TaskService.cs), [Validation/](src/TaskTracker.Application/Validation/) |
| **Infrastructure** | EF Core `DbContext`, entity configuration, repositories, migrations, seed data | [AppDbContext.cs](src/TaskTracker.Infrastructure/Persistence/AppDbContext.cs), [Repositories/](src/TaskTracker.Infrastructure/Repositories/) |
| **Api** | Thin controllers, global error handling, DI wiring, Swagger, CORS | [Program.cs](src/TaskTracker.Api/Program.cs), [GlobalExceptionHandler.cs](src/TaskTracker.Api/Middleware/GlobalExceptionHandler.cs) |

### Patterns used and why

- **Repository and unit of work.** Repositories only *stage* changes, and the service calls `IUnitOfWork.SaveChangesAsync()` once per use case, so a use case commits as one transaction. `AppDbContext` implements `IUnitOfWork`, so there's no extra wrapper class.
- **Dependency injection.** Each layer registers itself (`AddApplication()`, `AddInfrastructure(config)`), which keeps `Program.cs` short. `TimeProvider` is injected, so date logic is testable.
- **DTOs.** Entities never leave the API. Mapping is plain extension methods (no AutoMapper), so every field is visible and easy to debug.
- **Validation.** FluentValidation runs inside the services, not in MVC filters, so the same rules apply whatever calls the service. A task pointing at a missing project is a 400 on `ProjectId`, not a 404.
- **Global error handling.** One `IExceptionHandler` maps exceptions to [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) ProblemDetails. Controllers have no try/catch, and a 500 never leaks a stack trace.
- **Efficient queries.** Project task counts come from SQL subqueries rather than loading every task. Reads use `AsNoTracking`. Text search escapes `LIKE` wildcards.

## API

| Method | Route | Description | Success | Errors |
|---|---|---|---|---|
| GET | `/api/projects` | All projects with task counts and % complete | 200 | |
| GET | `/api/projects/{id}` | One project | 200 | 404 |
| POST | `/api/projects` | Create | 201 + `Location` | 400, 409 duplicate name |
| PUT | `/api/projects/{id}` | Update | 200 | 400, 404, 409 |
| DELETE | `/api/projects/{id}` | Delete project and its tasks (cascade) | 204 | 404 |
| GET | `/api/tasks?projectId&status&priority&search&page&pageSize` | Filtered, paged search | 200 | 400 bad paging |
| GET | `/api/tasks/{id}` | One task | 200 | 404 |
| POST | `/api/tasks` | Create | 201 + `Location` | 400 |
| PUT | `/api/tasks/{id}` | Update | 200 | 400, 404 |
| PATCH | `/api/tasks/{id}/status` | Change status only | 200 | 400, 404 |
| DELETE | `/api/tasks/{id}` | Delete | 204 | 404 |
| GET | `/health` | Health check | 200 `Healthy` | |

Enums are sent as strings (`"InProgress"`, `"High"`). A validation error looks like this:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "Name": ["'Name' must not be empty."] },
  "traceId": "00-b27d8148…"
}
```

## Tech stack

| Concern | Choice |
|---|---|
| Runtime | .NET 10 (LTS), ASP.NET Core Web API with controllers |
| Data | EF Core 10, SQL Server (SQLite for demo mode and integration tests) |
| Validation | FluentValidation 12 |
| API docs | Swashbuckle 10 (OpenAPI 3.0) with XML doc comments |
| Tests | xUnit, Moq, FluentAssertions 7 (Apache-2.0 licensed), `WebApplicationFactory` |

## Accessibility notes

An API has no UI, but its error format decides how accessible the forms built on it can be:

- Validation errors are **keyed by field name** (`errors.Name`), so the Angular client attaches each server message to its input through `aria-describedby`. Server-only rules, such as a duplicate project name (409), show next to the field like any client-side error.
- Messages are complete sentences ("Due date must be on or after the start date."), ready to be read aloud as they are.
- Status and priority are returned as stable names, so the UI can show them as text rather than relying on color.

## Run it

Prerequisite: [.NET 10 SDK](https://dotnet.microsoft.com/download).

**With SQL Server (default).** Start the container from the repo root, then run the API:

```bash
docker compose up -d                       # SQL Server 2022, sa password in docker-compose.yml (local dev only)
cd backend
dotnet run --project src/TaskTracker.Api   # http://localhost:5080/swagger
```

In Development the API applies the EF Core migrations and seeds demo data on startup (`Database:ApplyMigrationsOnStartup`, `Database:SeedDemoData`). Override the connection string with the `ConnectionStrings__TaskTrackerDb` environment variable or user-secrets.

**Without SQL Server (SQLite demo mode):**

```bash
dotnet run --project src/TaskTracker.Api --launch-profile demo-sqlite
```

**Migrations:**

```bash
dotnet tool install --global dotnet-ef --version 10.0.16
dotnet ef migrations add <Name> --project src/TaskTracker.Infrastructure --startup-project src/TaskTracker.Api --output-dir Persistence/Migrations
```

## Tests

```bash
cd backend
dotnet test
```

| Project | Count | What it covers |
|---|---|---|
| `TaskTracker.UnitTests` | 32 | Domain rule (completion timestamp, overdue), every validator, both services with mocked repositories (not found, conflict, validation, trimming, clock) |
| `TaskTracker.IntegrationTests` | 15 | The real HTTP pipeline via `WebApplicationFactory` over an in-memory SQLite database: CRUD round trips, 201 + Location, 400/404/409 ProblemDetails, cascade delete, filtering, paging, case-insensitive search, literal `%` search, enum JSON shape, `/health` |

## Project structure

```
backend/
├── TaskTracker.slnx
├── src/
│   ├── TaskTracker.Domain/          Entities/, Enums/
│   ├── TaskTracker.Application/     Abstractions/, Common/, Dtos/, Mapping/, Services/, Validation/, DependencyInjection.cs
│   ├── TaskTracker.Infrastructure/  Persistence/ (DbContext, Configurations, Migrations, DbSeeder), Repositories/
│   └── TaskTracker.Api/             Controllers/, Middleware/, Program.cs, appsettings*.json
└── tests/
    ├── TaskTracker.UnitTests/
    └── TaskTracker.IntegrationTests/
```
