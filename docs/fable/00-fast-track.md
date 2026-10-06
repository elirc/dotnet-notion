# 00 — Fast Track: One Weekend to Oriented

Goal: by Sunday night you can run the whole system, trace one request from a keystroke in the browser to a row in PostgreSQL, and have made one safe, verified change. This is the minimum bar before touching any ticket.

## Saturday morning — run everything (90 min)

Follow the root [README](../../README.md), with one correction to the API command:

```powershell
docker compose up -d          # PostgreSQL + Redis
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project src/NetNotion.Api --urls http://localhost:5088
cd client; npm install; npm run dev
```

Why the two extra settings (read the files, don't take this on trust):

- The client calls the relative base `/api/v1` (`client/src/api/client.ts:3`), and the Vite dev server proxies `/api` and `/healthz` to `http://localhost:5088` (`client/vite.config.ts:6-11`). The repo has no `Properties/launchSettings.json` and no `Urls` setting in `appsettings.json`, so a bare `dotnet run` listens on Kestrel's default port instead and every client call fails through the proxy.
- Swagger is only mapped when `app.Environment.IsDevelopment()` (`src/NetNotion.Api/Program.cs:80-84`). Without a launch profile nothing sets the environment, so it defaults to Production and `/swagger` returns 404.

On startup the API applies the migration and seeds the demo user (`src/NetNotion.Infrastructure/Seed/SeedData.cs:18,25`) because `"SeedData": true` in `appsettings.json`.

Log in at `http://localhost:5173` as `demo@netnotion.local` / `Password123!`.

Then prove to yourself each moving part is real:

1. Open `http://localhost:5088/swagger` — this is the API's own map of itself.
2. Open a page in the client, type into a block, and watch the save indicator go `Saving → Saved`.
3. Connect to the database and look at what you just did:
   ```powershell
   docker exec -it $(docker ps -qf "name=postgres") psql -U netnotion -d netnotion
   ```
   ```sql
   \dt                          -- the tables: users, workspaces, pages, blocks, ...
   select "Id", "Title", "Version" from pages;
   select "Id", "Content", "SortKey" from blocks limit 5;
   ```
   Notice `Content` is JSON — blocks store their body as JSONB, not columns.
4. Watch the API console while you type in the editor. Serilog logs every request; find the `POST /api/v1/blocks/batch` lines. That's autosave.

**Write down:** what happens in the `blocks` table when you edit text? (Hint: compare `Version` before and after.)

## Saturday afternoon — trace one request end-to-end (3 hours)

The single most valuable flow in this codebase is **autosave**. Trace it with the code open, in this exact order:

| # | Stop | File | What to notice |
|---|---|---|---|
| 1 | Keystroke | `client/src/components/BlockEditor.tsx` → `updateBlock` | 650 ms debounce, then `save.mutate(...)` builds a mutation batch |
| 2 | HTTP call | `client/src/api/queries.ts` → `batchBlocks` and `client/src/api/client.ts` → `api()` | Bearer token from localStorage; errors become thrown `Error`s |
| 3 | Controller | `src/NetNotion.Api/Controllers/BlocksController.cs` | Controllers are thin: they build a command and hand it to MediatR |
| 4 | Pipeline | `src/NetNotion.Application/Common/ValidationBehavior.cs` | Every command passes through FluentValidation *before* its handler runs |
| 5 | Handler | `src/NetNotion.Application/Blocks/BatchBlockMutationsCommand.cs` | Auth check → permission check → apply each mutation → bump page version → save |
| 6 | Permissions | `src/NetNotion.Infrastructure/Permissions/PermissionService.cs` | Workspace role gives a base access level; explicit page permissions override it, walking up the page tree; result cached in Redis for 5 minutes |
| 7 | Persistence | `src/NetNotion.Infrastructure/Persistence/AppDbContext.cs` + `EntityConfigurations.cs` | `blocks.Content` is `jsonb`; `pages` carries an `xmin` row version |
| 8 | Response | back in `BlockEditor.tsx` → `onSuccess` | `hadConflicts` drives the save-status pill; the page query is invalidated so fresh data reloads |

Do the trace twice. First pass: just follow the thread. Second pass: at each stop, write one sentence in your notebook — *what could go wrong here?* (Don't look anything up. Wrong guesses are fine; you'll revisit this list in Module 04 and be surprised how much you caught.)

## Sunday morning — run the tests, break something on purpose (2 hours)

```powershell
dotnet test
```

Know what you're looking at: the solution has five `[Fact]`s in total, and two of them are skipped by design. `AuthFlowTests.Register_returns_tokens` is `[Fact(Skip = "Requires Redis test container wiring in CI.")]` and `SmokeTests` is `[Fact(Skip = "Run after starting API and client locally.")]`. So a green run means **3 passed, 2 skipped**: `FractionalIndexTests` (2) and `PageTests` (1).

Now break the code deliberately and watch the safety net (or its absence):

1. In `src/NetNotion.Domain/Common/FractionalIndex.cs:27`, change `(prevDigit + nextDigit) / 2` to `(prevDigit + nextDigit)`. Predict first: `Between("A", "C")` now computes index 10 + 12 = 22, which is `'M'`. Run `dotnet test`. Which test fails, and how clear is the message?
2. Revert. In `src/NetNotion.Domain/Pages/Page.cs:26`, make `Rename` stop trimming the title (`: title`). Run the tests. Does anything fail? (`PageTests` only renames to `"  "`, which still takes the `IsNullOrWhiteSpace` branch.) What does that tell you about coverage here?
3. Revert everything: `git checkout -- .` and confirm `git status` is clean.

**Lesson to internalize:** the tests here are a *thin* net. Some parts of this codebase are protected; most aren't. Module 05 makes you the person who fixes that.

## Sunday afternoon — one safe change (2 hours)

Make a change that is visible, low-risk, and forces you through the full loop:

> In `client/src/components/BlockEditor.tsx:133`, the save-status text for a conflict is "Saved with newer remote changes". Change `statusText` to how you'd phrase it better, run the client, force the state (open the same page in two tabs, edit in both), and see your text live.

Then reset it (`git checkout -- client`), or keep it if you genuinely think it's better and write the three-sentence PR description you'd use to propose it.

## Checkpoint

You're done with the fast track when you can do all of this without notes:

- [ ] Start infra, API, and client from a cold machine.
- [ ] Name the eight stops of the autosave trace in order.
- [ ] Explain in one sentence each: what MediatR does here, what the ValidationBehavior does, what PermissionService checks, and why `blocks.Content` is JSONB.
- [ ] Show a lab notebook with at least five "what could go wrong here?" guesses.

Next: [Module 01 — Codebase Map](01-codebase-map.md).
