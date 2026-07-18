# 01 — Codebase Map

Goal: navigate this repo the way a local navigates their city — by landmarks and neighborhoods, not by GPS. Merges the old plan's "system map", "file reading order", "domain glossary", "runtime and tooling map", and "key flows" into one document, because they're one skill.

## The system at one glance

```
Browser (React + TypeScript + Vite + TanStack Query)
   │  fetch, Bearer JWT from localStorage        client/src/
   ▼
ASP.NET Core Web API (.NET 8)                    src/NetNotion.Api/
   │  Controllers build MediatR commands/queries
   ▼
Application layer (CQRS-lite)                    src/NetNotion.Application/
   │  ValidationBehavior → Handler → abstractions (IAppDbContext, IPermissionService, …)
   ▼
Domain layer (entities + rules, no dependencies) src/NetNotion.Domain/
   ▲
   │  implemented by
Infrastructure                                   src/NetNotion.Infrastructure/
   ├── EF Core + PostgreSQL  (data, JSONB blocks, xmin concurrency)
   ├── Redis                 (permission cache via IDistributedCache)
   ├── Hangfire              (hourly page snapshot job, Postgres-backed)
   └── JWT / BCrypt          (tokens, password hashing)
```

The dependency rule that makes this "clean architecture": **arrows point inward.** `Domain` references nothing. `Application` references only `Domain`. `Api` and `Infrastructure` reference `Application`. When you're lost, ask "which layer am I in?" and the answer tells you what the file is *allowed* to know about.

## Neighborhoods (what lives where, and the one file to read first in each)

| Neighborhood | Start here | What the neighborhood does |
|---|---|---|
| `src/NetNotion.Api` | `Program.cs` | Composition root: middleware order, DI wiring, rate limiting, the Hangfire recurring job. Read top to bottom — it's the table of contents for the whole backend. |
| `src/NetNotion.Api/Controllers` | `PagesController.cs` | Thin HTTP adapters. Pattern: bind route/body → `Sender.Send(command)` → status code. If you find business logic in a controller, that's a smell. |
| `src/NetNotion.Application` | `Blocks/BatchBlockMutationsCommand.cs` | One file per use case: `record` command/query + FluentValidation validator + handler, together. This "vertical slice in one file" convention is the most important one in the repo. |
| `src/NetNotion.Application/Abstractions` | `IAppDbContext.cs` | The ports. Application code depends on these interfaces; Infrastructure supplies the adapters. |
| `src/NetNotion.Domain` | `Pages/Page.cs`, then `Common/` | Entities with private setters and behavior methods (`Rename`, `Move`, `TouchVersion`). `Common/` holds the base classes: `Entity`, `AuditableEntity`, `SoftDeletableEntity`, plus `FractionalIndex`. |
| `src/NetNotion.Infrastructure` | `DependencyInjection.cs` | The adapters: `AppDbContext`, `PermissionService`, `PostgresSearchService`, `TokenService`, `PageSnapshotJob`, seed data. `DependencyInjection.cs` lists everything this layer provides. |
| `client/src` | `routes/App.tsx`, then `api/` | `api/client.ts` (fetch wrapper + auth storage), `api/queries.ts` (every endpoint call in one place), components for the editor, sidebar tree, comments, versions. |
| `tests/` | `NetNotion.UnitTests` | Unit (domain), integration (auth flow), E2E (smoke). Deliberately thin — see Module 05. |

## Reading order (first two weeks)

Read code in dependency order, inside-out — the same direction the architecture points:

1. **Domain, `Common/` first:** `Entity.cs`, `AuditableEntity.cs`, `SoftDeletableEntity.cs`, `DomainException.cs`, `FractionalIndex.cs`. Everything else stands on these.
2. **Domain entities:** `Workspace`, `WorkspaceMember`, `WorkspaceRole`, `User`, `RefreshToken`, `Page`, `PageAccess`, `PagePermission`, `PageVersion`, `Block`, `BlockType`, `CommentThread`, `Comment`, `Notification`. Small files; read all of them.
3. **Application, one slice end to end:** `Pages/CreatePageCommand.cs` — it touches permissions, fractional indexing, and persistence in ~60 lines.
4. **The pipeline plumbing:** `Common/ValidationBehavior.cs`, `Common/ForbiddenException.cs`, `Common/NotFoundException.cs`.
5. **Api:** `Program.cs`, `Middleware/`, `Auth/CurrentUser.cs`, two controllers of your choice.
6. **Infrastructure:** `Persistence/EntityConfigurations.cs` (the real database schema lives here, not in the entities), `Permissions/PermissionService.cs`, `Search/PostgresSearchService.cs`, `Background/PageSnapshotJob.cs`, `Seed/SeedData.cs`.
7. **Client:** `api/client.ts` → `api/queries.ts` → `api/types.ts` → `components/BlockEditor.tsx` → `components/SidebarTree.tsx` → the rest.

## Domain glossary

Learn these as *this repo's* definitions, not the dictionary's:

- **Workspace** — the top-level container. Membership + role (`Owner`, `Admin`, `Member`, `Guest`) lives on `WorkspaceMember`.
- **Page** — a node in a tree (`ParentPageId`), ordered among siblings by `SortKey`. Carries a `Version` counter bumped by `TouchVersion()` on every meaningful change.
- **Block** — a unit of page content (`Paragraph`, `Heading`, `Todo`, `Code`, …). Content is a `JsonDocument` stored as JSONB — the shape varies by type and is *not* enforced by the database. Blocks also form a tree (`ParentBlockId`) and order by `SortKey`.
- **SortKey / fractional index** — a base62 string generated by `FractionalIndex.Between(prev, next)` so an item can be inserted between two others without renumbering siblings. The invariant: plain ordinal string ordering of keys *is* the display order.
- **PageAccess** — `None < View < Comment < Edit < FullAccess` (see `PageAccess.cs` for the exact ladder). Note the code compares with `<`, so the enum's numeric order *is* the security model.
- **Permission inheritance** — your workspace role grants a base access; an explicit `PagePermission` on the page or any ancestor overrides it (nearest ancestor wins). Implemented in `PermissionService.GetPageAccessAsync`.
- **PageVersion** — a JSONB snapshot of a page + blocks, created on demand (history panel) or hourly by `PageSnapshotJob`. "Restore" rebuilds the page from a snapshot.
- **Soft delete** — `IsDeleted` flag via `SoftDeletableEntity`; queries must remember `!x.IsDeleted`. Trash/restore rides on this.
- **Batch block mutation** — the autosave unit: up to 100 create/update/move/delete operations applied in one request, one transaction, one page-version bump.
- **Idempotency key** — sent by the client on each batch (`crypto.randomUUID()`). *Read the handler and note what it does with it.* (Spoiler for Module 04: nothing. Yet.)
- **xmin** — PostgreSQL's system column, mapped in `PageConfiguration` as a row version so EF Core detects concurrent writes to the same page row.

## Key flows to trace (after autosave)

You traced autosave in the fast track. Trace these four the same way — two passes, "what could go wrong" notes at each stop:

1. **Login → authenticated request.** `Login.tsx` → `AuthController` → `LoginCommand` (BCrypt verify, refresh token issued as random 64 bytes, stored as SHA-256 hash) → `TokenService` → client stores `AuthResponse` in localStorage → `client.ts` attaches the Bearer header → `CurrentUser` reads claims on the server.
2. **Sidebar tree.** `SidebarTree.tsx` → `GET /workspaces/{id}/tree` → `GetPageTreeQuery` (flat query, then recursive `BuildTree` in memory).
3. **Search.** Search box → `SearchController` → `SearchPagesQuery` → `PostgresSearchService` (raw-SQL Postgres full-text search, then a per-result permission filter).
4. **Version history + restore.** `VersionPanel.tsx` → list/create/restore endpoints in `PagesController` → snapshot JSON in `PageVersions`.

## Runtime & tooling facts worth memorizing

- Middleware order in `Program.cs` is load-bearing: correlation ID → exception handler → request logging → CORS → rate limiter → authn → authz. The exception middleware is what turns thrown `NotFoundException`/`ForbiddenException`/`ValidationException` into 404/403/400 ProblemDetails — handlers just `throw`.
- Rate limiting: fixed window, 120 requests/min per client IP, applied to **all** controllers via `MapControllers().RequireRateLimiting("public")`.
- All persistence config (table names, max lengths, indexes, JSONB columns, `xmin`) is in `EntityConfigurations.cs` — entities themselves are persistence-ignorant.
- Migrations: `dotnet ef migrations add <Name> --project src/NetNotion.Infrastructure --startup-project src/NetNotion.Api`.
- Seeding runs on startup unless `SeedData=false` in config.
- Frontend server state is TanStack Query; there is no Redux. Local editor state (`draftBlocks`) is React state synced from the query cache.

## Exercises

1. **Draw the map from memory.** Close everything and redraw the system diagram at the top, with at least one real file path per box. Compare; note what you missed.
2. **Dependency audit.** Open each `.csproj` under `src/`. Write down the project references and confirm the arrows all point inward. Which project has the most NuGet packages, and why does that make sense?
3. **Glossary quiz (do it cold):** What decides display order of sibling pages? What happens to `Page.Version` when a block inside it is edited? Which ancestor's `PagePermission` wins if both parent and grandparent have one?
4. **Schema archaeology.** From `EntityConfigurations.cs` alone, write the SQL `CREATE TABLE` you'd expect for `blocks`. Then compare against `\d blocks` in psql.

## Checkpoint

Produce a one-page "tour guide" doc in your notebook: the diagram, the five flows with file paths, and your top three "this surprised me" notes. You'll reuse it verbatim in Module 07 when you practice explaining systems to others.
