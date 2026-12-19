# TaskFlow

Internal project and task workflow management system: projects, project-level roles, task lifecycle with Team Leader review,
dependencies, comments and attachments, notifications, dashboards, reports and an audit trail.
Built from the _TaskFlow Business Analysis v1.0_ document.

|              |                                                                                          |
| ------------ | ---------------------------------------------------------------------------------------- |
| Backend      | .NET 10, ASP.NET Core Web API, EF Core, PostgreSQL                                       |
| Architecture | Clean Architecture, 4 projects, Repository + Unit of Work                                |
| Extras       | Optimistic concurrency, idempotency, Redis cache-aside, outbox + Hangfire, JWT           |
| Tests        | xUnit: unit tests and integration tests (real PostgreSQL through Testcontainers)         |
| Frontend     | React + TypeScript + Vite, Tailwind CSS, axios, TanStack Query, React Hook Form, Zustand |
| Runs with    | Docker Compose                                                                           |

## Run everything with Docker

```bash
cp .env.example .env        # then edit the secrets
docker compose up --build
```

| What                                   | Where                                                                                                       |
| -------------------------------------- | ----------------------------------------------------------------------------------------------------------- |
| Frontend                               | http://localhost:8081                                                                                       |
| API                                    | https://localhost:60393 (health: `/health`, background jobs dashboard: `/hangfire`, basic auth from `.env`) |
| Mailpit (every email the system sends) | http://localhost:8025                                                                                       |

The first Admin is created on startup from `ADMIN_EMAIL` / `ADMIN_PASSWORD` (default `admin@taskflow.local` / `Admin@12345`: change it).

## Run it for development

```bash
docker compose up db redis mailpit -d              # infrastructure only
dotnet run --project src/TaskFlow.API              # API on the port shown in the console (uses appsettings.Development.json)
cd frontend && cp .env.example .env && npm install && npm run dev   # http://localhost:5173
```

### Database and migrations

The schema is code-first. `docs/taskflow_schema.sql` is the reference design the model follows.
Before the first migration exists the API creates the schema from the model on startup. Create the real migration with:

```bash
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate --project src/TaskFlow.Infrastructure --startup-project src/TaskFlow.API --output-dir Persistence/Migrations
```

From then on the API applies migrations on startup (`Database:InitializeOnStartup`). If you ran the API before creating the first migration, drop the database once.

## Tests

```bash
dotnet test tests/TaskFlow.UnitTests          # domain rules, cache stampede protection
dotnet test tests/TaskFlow.IntegrationTests   # needs Docker running (starts PostgreSQL with Testcontainers)
```

The integration tests run the real API against a real PostgreSQL and cover the lifecycle and permissions, two Team Leaders reviewing at once,
stale-RowVersion edits, finish-to-start dependencies with cycle refusal, and idempotent retries.

## Architecture

```
src/
  TaskFlow.Domain          entities with business rules, enums, Result/Error, repository + Unit of Work interfaces
  TaskFlow.Application     services (+ interfaces), DTOs, caching helper, background-job logic, abstractions (JWT, hashing, email, storage)
  TaskFlow.Infrastructure  DbContext, one configuration file per entity, repositories, Unit of Work, security, Redis, Hangfire, email, storage
  TaskFlow.API             controllers, middleware, filters, Program.cs
tests/                     TaskFlow.UnitTests, TaskFlow.IntegrationTests
frontend/                  React app
postman/                   API collection (outside the solution on purpose)
docs/                      reference database schema
```

Dependencies point inward: `Domain` depends on nothing; `Application` on `Domain`; `Infrastructure` on both; `API` on `Application`
(and on `Infrastructure` only to register services in `Program.cs`).

Rules the code follows:

- Services only use the **Unit of Work**; no `DbContext`, no EF Core inside `Application`.
- Controllers only use **service interfaces**; they translate a `Result` into an HTTP response and contain nothing else.
- Expected business failures are `Result`/`Error` values (mapped to 400/403/404/409). Exceptions are for the unexpected, plus the two the Unit of Work raises: `ConcurrencyException` and `DuplicateEntityException` (both 409).
- Repository interfaces live in the Domain; a generic repository (CRUD) is inherited by the specific ones. Entities with composite keys have their own small repositories.

## Where each concept lives

| Concept                          | How it works                                                                                                                                                          | Where                                                                                                                      |
| -------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------- |
| **Optimistic concurrency**       | `RowVersion` is mapped to PostgreSQL `xmin`; the client sends back the version it read, `UPDATE ... WHERE xmin = @original`                                           | `Persistence/Configurations/ConfigurationExtensions.cs`, `UnitOfWork.SetExpectedRowVersion`, `UnitOfWork.SaveChangesAsync` |
| **Two reviewers at once**        | Both load the task `UnderReview`; the second save fails (409)                                                                                                         | `TaskWorkflowService.ReviewAsync`                                                                                          |
| **Idempotency**                  | `Idempotency-Key` header: key inserted first (unique), response stored, retry gets it back; failed requests release the key                                           | `API/Filters/IdempotencyFilter.cs`, `Application/Services/IdempotencyService.cs`, table `idempotency_keys`                 |
| **Caching (Cache-Aside, Redis)** | Role/membership and project basics are cached by the services and invalidated on every change; lock on cache miss + TTL jitter; a broken cache never breaks a request | `Application/Caching/*`, `ProjectAccessService`                                                                            |
| **No dashboard cache**           | Dashboards change with every task operation; they are aggregates over indexed columns                                                                                 | `DashboardService`                                                                                                         |
| **Outbox + background jobs**     | In-app notification and an outbox row are written in the same transaction; a Hangfire job delivers the emails (at-least-once)                                         | `NotificationPublisher`, `OutboxProcessor`, `BackgroundJobs/HangfireExtensions.cs`                                         |
| **Due-soon / overdue reminders** | Recurring job, once per task and due date. Overdue is computed, never a status                                                                                        | `ReminderService`                                                                                                          |
| **Finish-to-start dependencies** | Cycle check with a recursive CTE + a per-project advisory lock inside the transaction                                                                                 | `TaskDependencyRepository.WouldCreateCycleAsync`                                                                           |
| **Soft delete / audit**          | Tasks keep their row (reason, actor, time); members are soft-removed so history stays valid; `activity_logs`                                                          | `ProjectTask`, `ProjectMember`, `ActivityLogger`                                                                           |
| **Project-level authorization**  | Role per project, Admin system-level; checked in services                                                                                                             | `ProjectAccessService`, `ProjectAccess`                                                                                    |

## Decisions taken where the Business Analysis left a detail open

| Open item                                              | Decision                                                                                                                           |
| ------------------------------------------------------ | ---------------------------------------------------------------------------------------------------------------------------------- |
| Unfinished tasks when a project is completed           | Completing is refused while open tasks exist, unless the request says to cancel them (they are cancelled with a recorded reason)   |
| What a Team Leader can do with an employee's rejection | Mark it handled, optionally unassigning that employee (the task must keep at least one assignee)                                   |
| Simultaneous reviews by several Team Leaders           | First wins, the other gets 409                                                                                                     |
| Attachments                                            | Max 10 MB, allowed extensions in settings, stored on disk behind `IFileStorage` (swap for cloud storage without touching services) |
| Reminder timing                                        | "Due soon" 24 hours before the due date; checks every 15 minutes; one notification per due date                                    |
| Dependency cycles                                      | Refused (409) with a recursive query inside a transaction                                                                          |
| Approval                                               | A Team Leader's approval completes the task in the same transaction; the decision is kept in `task_reviews`                        |
| Assignees                                              | Active members with the Employee role of that project                                                                              |

## Hosting notes

- **PostgreSQL on Neon**: use the _direct_ (non-pooled) connection string, at least for Hangfire (`ConnectionStrings:HangfireConnection`): it relies on session-level locks. Hangfire polls, so it keeps a Neon free-tier compute awake.
- **Backend on MonsterASP.NET**: publish with `dotnet publish -c Release`. Set the same settings as environment variables or in `appsettings.Production.json` (`Jwt__Secret`, connection strings, `Cors__AllowedOrigins__0`). Hangfire jobs only run while the app is awake: use the host's always-on option or a keep-alive ping.
- **Redis**: there is none on the shared host. Use a hosted Redis (for example Upstash) in `ConnectionStrings:Redis`, or leave it empty: the cache then runs in memory with the same code.
- **Frontend on Vercel or GitHub Pages**: `npm run build`, set `VITE_API_URL` to the API address. The API must list the frontend origin in `Cors:AllowedOrigins`. The app uses client-side routes: on GitHub Pages add a `404.html` copy of `index.html`.

## Known limitations

- A deactivated user keeps a valid JWT until it expires (60 minutes by default). A short expiry is the mitigation; a token blacklist or refresh tokens would be the next step.
- Local disk storage for attachments is not shared between several API instances.
- The idempotency lock and cache stampede lock are per process (one API instance); with several instances duplicates are still prevented by the database key, and the cache lock reduces N rebuilds to one per instance.
