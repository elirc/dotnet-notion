# 02 — Stack Mental Models

Goal: stop treating the frameworks as magic. For each layer of the stack you should hold a small, *predictive* mental model — one good enough to answer "what will happen if…" before you run the code. Every model below is anchored to a file in this repo where you can watch it in action.

## .NET runtime: async, DI lifetimes, and the request scope

**The model:** ASP.NET Core gives every HTTP request its own DI *scope*. Scoped services (like `AppDbContext` and `CurrentUser`) are created once per request and disposed at the end. Singletons (like `TokenService`, `SystemClock`) live for the process. `async/await` is not threads — it's a way to *release* the thread while I/O (Postgres, Redis) is in flight, which is why every handler takes and forwards a `CancellationToken`.

**Watch it here:** `src/NetNotion.Infrastructure/DependencyInjection.cs` — note which registrations are `AddScoped` vs `AddSingleton`. Then answer:

- Why must `AppDbContext` be scoped, never singleton? (Hint: it tracks entities and is not thread-safe.)
- Why is it safe for `TokenService` to be a singleton? (Hint: what state does it hold?)
- `PageSnapshotJob` is scoped but runs from Hangfire, not a request. Who creates its scope?

**Prediction drill:** if you injected `AppDbContext` into a singleton, what error would you get and *when* — at startup, first request, or never? Write your answer, then try it on a branch.

## ASP.NET Core: the pipeline is a list, and order is the behavior

**The model:** a request walks the middleware list in `Program.cs` top to bottom; the response walks back up. Anything above `UseAuthentication` runs for unauthenticated requests too. The exception middleware sits near the top so it can catch anything thrown below it — including from your handlers — and translate exception *types* into status codes (`src/NetNotion.Api/Middleware/ExceptionHandlingMiddleware.cs`).

**Consequences you can now predict:**

- Handlers never return error status codes; they `throw NotFoundException` / `ForbiddenException` / `DomainException` and the middleware maps them to 404/403/422. This keeps the Application layer HTTP-free.
- The mapping has a sharp edge: `InvalidOperationException` → **409 Conflict**. So when `BatchBlockMutationsCommandHandler` throws `InvalidOperationException` for an unknown operation name, the client sees a misleading 409 instead of a 400. Keep that in your pocket for Module 06.
- Rate limiting (120/min, fixed window, keyed on `RemoteIpAddress`) runs *before* auth. Question worth pondering: what happens to that per-IP key if this API ever sits behind a reverse proxy?

## MediatR + FluentValidation: CQRS-lite as a convention, not a framework

**The model:** a controller builds an immutable `record` (a *command* if it writes, a *query* if it reads) and hands it to MediatR's `Sender`. MediatR finds the one handler for that record type. Before the handler runs, every registered `IPipelineBehavior` wraps it — here just `ValidationBehavior` (`src/NetNotion.Application/Common/ValidationBehavior.cs`), which runs all FluentValidation validators for that command and throws `ValidationException` (→ 400) on failure.

So the real request pipeline is:

```
Controller → ValidationBehavior → Handler → (abstractions → Infrastructure)
```

**Why bother?** Three things fall out of the pattern: (1) every use case is one greppable file — `Application/Pages/RenamePageCommand.cs` *is* the rename feature; (2) validation is impossible to forget, because it's structural, not disciplinary; (3) handlers are testable without HTTP.

**Cost:** indirection. Nothing in `PagesController` tells you where `RenamePageCommand` is handled — you must learn the convention (same file as the command). This trade — grep-ability of features vs. traceability of calls — is the central argument in Module 03's critique section.

**Drill:** pick `CreateCommentThreadCommand.cs` and, without running anything, write down: the validator rules, the exceptions the handler can throw, and the HTTP status each becomes. Verify with Swagger.

## EF Core: a change tracker with a save button

**The model:** the `DbContext` is an in-memory *unit of work*. Queries materialize tracked entities; you mutate them with domain methods (`page.Rename(...)`); nothing hits the database until `SaveChangesAsync`, which computes diffs and writes them in **one transaction**. This is why `BatchBlockMutationsCommandHandler` can apply 100 mutations and call `SaveChangesAsync` once — atomicity for free.

**The three facts that prevent 90% of EF surprises:**

1. **LINQ is translated, not executed.** `db.Pages.Where(...)` becomes SQL. Anything untranslatable either fails or silently pulls rows into memory. When in doubt, log the SQL. Out of the box you won't see it: `appsettings.json` sets the Serilog override `"Microsoft": "Warning"`, which hides EF Core's `Microsoft.EntityFrameworkCore.Database.Command` logs (they are Information level). Add `"Microsoft.EntityFrameworkCore.Database.Command": "Information"` under `Serilog:MinimumLevel:Override` locally (don't commit it). The OpenTelemetry tracing in `Program.cs:70-72` doesn't help here either: no exporter is configured, so those spans go nowhere.
2. **The schema lives in `EntityConfigurations.cs`,** not the entity classes. JSONB columns, unique indexes, string conversions for enums, and `xmin` as a row version are all declared there.
3. **`xmin` concurrency:** Postgres stamps every row with the transaction id that last wrote it. `PageConfiguration` and `BlockConfiguration` both map it as a row version (`EntityConfigurations.cs:66` and `:81`), so EF adds `WHERE xmin = <original>` to page and block updates; if another transaction changed the row between your read and your `SaveChangesAsync`, you get `DbUpdateConcurrencyException` instead of a silent lost write. Two consequences to predict: (a) every batch save calls `page.TouchVersion()`, so two overlapping saves to the *same page* race on the `pages` row even when they edit different blocks; (b) `DbUpdateConcurrencyException` is not in the middleware's map, so the loser gets a **500** and the editor shows "Save failed". Blocks *also* carry an application-level `Version` counter, used only to compute `hadConflicts`: compare how `Block.Update` treats `expectedVersion` (Module 04 makes this a kata).

**Drill:** predict the SQL for `GetPageTreeQueryHandler`'s query (projection, filter, order). Then capture the real SQL from logs and diff your prediction.

## PostgreSQL specifics this repo leans on

- **JSONB** for block content and version snapshots: schema flexibility per block type, at the price of no DB-level validation and trickier querying. `PostgresSearchService` pays that price — it full-text-searches `coalesce(b."Content"::text, '')` with `to_tsvector` (`PostgresSearchService.cs:20`). The migration *does* create a GIN index on `to_tsvector('english', "Content"::text)` (`InitialCreate.cs:97`), but an expression index is only usable when the query's expression matches it, and the `coalesce(...)` wrapper means it doesn't. Module 05 has you prove that with `EXPLAIN`.
- **Full-text search** via `to_tsvector('english', …) @@ plainto_tsquery(…)` in raw SQL through `FromSqlInterpolated`. Important non-bug to internalize: interpolated values in `FromSqlInterpolated` become *parameters*, not string concatenation — this is safe from SQL injection even though it looks scary. (Being able to say *why* it's safe is a senior-signal.)
- **Fractional index keys** instead of integer positions: `FractionalIndex.Between("A", "C") == "B"`. Inserting between neighbors never renumbers siblings, so concurrent inserts rarely collide. The invariant to remember: **ordinal string comparison of keys must equal display order.** Any code that generates keys violating that invariant corrupts ordering silently — hold that thought for Module 05's property-testing exercise.

## React + TanStack Query: server cache vs. local draft

**The model:** TanStack Query is a *server-state cache*, keyed by `queryKey`. `useQuery(['page', pageId])` returns cached data and refetches per its staleness rules; `useMutation` + `invalidateQueries` is the write path. The golden rule: **server data lives in the query cache; only ephemeral UI state lives in `useState`.**

`BlockEditor.tsx` walks a deliberate line here: it copies `page.data.blocks` into local `draftBlocks` state (so typing is instant), debounces 650 ms, sends a batch mutation, then invalidates `['page', pageId]` to resync. That's an *optimistic-ish* pattern with a known failure mode: whatever arrives in the refetch clobbers local drafts typed during the save. Watch for it while typing quickly — you're studying a real trade-off, not a textbook.

**Drills:**

1. In the Network tab, type continuously for 3 seconds and count `POST /blocks/batch` calls. Explain the count from the debounce code.
2. Find the debounce timer in `updateBlock`. Where is it stored, and how many timers exist if the user edits three different blocks within 650 ms? Write down what you think happens to the first two blocks' saves. (This is a real defect; you'll fix it in Module 06.)
3. Open the same page in two tabs and edit in both. Explain the `hadConflicts` flag's journey from `BatchBlockMutationsCommandHandler` (line 38 and line 53) to the orange-brown `.save-status.conflict` pill (`client/src/styles/app.css:47`).

## TypeScript: types as contracts with the server

`client/src/api/types.ts` mirrors the C# DTOs by hand. There is no codegen, so the compiler checks client-internal consistency but *nothing* checks client↔server agreement. **The type system's guarantee ends at the network boundary** — `api<T>()` is a cast, not a validation. Drill: change a field name in `types.ts` and observe that nothing fails until runtime. What would you introduce to close this gap? (Candidates: OpenAPI codegen from Swagger, zod parsing at the boundary. Compare their costs.)

## Build & tooling map

| Task | Command | Notes |
|---|---|---|
| Backend build/test | `dotnet build` / `dotnet test` | Solution-wide from repo root; shared settings in `Directory.Build.props` |
| Run API | `dotnet run --project src/NetNotion.Api --urls http://localhost:5088` with `ASPNETCORE_ENVIRONMENT=Development` | Swagger at `/swagger` in Development only; port must match the Vite proxy |
| Migrations | `dotnet ef migrations add <Name> --project src/NetNotion.Infrastructure --startup-project src/NetNotion.Api` | Startup project matters: it supplies config/connection string |
| Client dev | `npm run dev` in `client/` | Vite dev server on 5173; proxies `/api` and `/healthz` to `http://localhost:5088` (`vite.config.ts`). API base is `VITE_API_BASE_URL` or `/api/v1` |
| Client build | `npm run build` | `tsc` then Vite bundle — type errors fail the build |
| Infra | `docker compose up -d` | Postgres + Redis; Hangfire uses the same Postgres |

## Checkpoint

In your notebook, write the six mental models in your own words, one short paragraph each, *each with a different example than this doc used*. If you can't produce a fresh example for a model, that model isn't yours yet — go back to its "watch it here" file.
