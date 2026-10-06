# 05 — Quality Engineering

Goal: own quality end to end — testing strategy, writing tests in this repo, systematic debugging, performance reasoning, security, and operability. One module because they're one job: *knowing whether the system works, before and after it ships.*

## 1. Testing strategy: what this repo has vs. what it needs

Inventory today (`tests/`):

- `NetNotion.UnitTests` — `FractionalIndexTests` (2 `[Fact]`s), `PageTests` (1). Pure domain, fast, no I/O. These are the only tests that actually run.
- `NetNotion.IntegrationTests` — `AuthFlowTests` (1 `[Fact]`, **skipped**: `Skip = "Requires Redis test container wiring in CI."`). It starts a Testcontainers Postgres but then builds a plain `WebApplicationFactory<Program>` without pointing the app at that container or at any Redis. Hosting works because of `public partial class Program;` at the bottom of `Program.cs`.
- `NetNotion.E2ETests` — `SmokeTests` (1 `[Fact]`, **skipped**: `Skip = "Run after starting API and client locally."`).

So `dotnet test` reports 3 passed, 2 skipped. Before tests 4–5 below can run, the integration project needs the wiring its skip message admits is missing: override `ConnectionStrings:DefaultConnection` with the container's connection string (and a Redis instance or a replacement `IDistributedCache`) via `WebApplicationFactory.WithWebHostBuilder`.

That's a *skeleton*, and knowing it's a skeleton is the strategic skill. The test-shape rule that matters more than any pyramid diagram: **put the test at the lowest level that can express the bug you're afraid of.**

| Fear | Lowest level that can catch it | Example here |
|---|---|---|
| Ordering math is wrong | unit | `FractionalIndex.Between` invariant |
| Handler forgets permission check | integration (or handler-level with fakes) | batch mutation as a Guest → 403 |
| Status-code mapping wrong | integration | unknown block op → currently 409 |
| EF query wrong under real SQL semantics | integration w/ real Postgres | soft-deleted pages excluded from tree |
| Autosave debounce loses edits | frontend component test | K4 from Module 04 |
| Whole flow rots | E2E smoke (a few, not many) | login → create page → type → reload |

**Strategy exercise:** for each of the nine katas in Module 04, name the lowest level that could have caught it, and estimate the cost of that test in minutes. Notice which bugs are cheap to trap (K6: one integration assert) versus expensive (K4: needs a component test harness the repo doesn't have yet).

## 2. Writing tests here (mechanics + conventions)

- **Domain unit tests** — plain xUnit + FluentAssertions, mirror `FractionalIndexTests` style: behavior-named methods (`Between_creates_key_between_neighbors`), one behavior per test.
- **Handler tests** — handlers take interfaces (`IAppDbContext`, `IPermissionService`, `IClock`, `ICurrentUser`), so you can test them with EF Core's in-memory/SQLite provider and hand-rolled fakes. Caution learned from Module 02: in-memory providers don't honor Postgres semantics (no `xmin`, different string comparison, no JSONB) — fine for logic tests, misleading for query tests.
- **Integration tests** — `WebApplicationFactory<Program>` + the real pipeline. This is where middleware mapping, validation wiring, auth, and rate limiting are testable *as configured*. Prefer these for anything involving status codes or headers.
- **Freeze time** via `IClock` — never `Task.Delay`-and-hope in a token-expiry test.

**Write these five tests, in this order** (they double as the safety net for Module 06 tickets):

1. Unit: `FractionalIndex.Between` returns a key strictly between bounds for a handful of hand-picked cases *including* `("A", "AU")` and `("A", "A0")`. Watch one of them fail against today's code. Welcome to test-first bug capture.
2. **Property test** (add FsCheck): ∀ valid keys a < b: `a < Between(a,b) < b` ordinally. Let the shrinker find the minimal counterexample — compare it with your K-drill answer. This is the single highest-leverage test in the repo: an ordering violation corrupts documents *silently*.
3. Handler: batch mutation by a user with `View` access → `ForbiddenException` (fake `IPermissionService` that throws).
4. Integration: wrong password on `/auth/login` → assert the status code you *believe correct* (401), watch it fail with 404, and keep the failing test as the spec for ticket G3.
5. Integration: unknown block operation → expect 400, observe 409. Ticket G2's spec.

Tests 4–5 demonstrate the senior habit: **encode the desired behavior as a failing test, then argue about the fix in the PR with the test as evidence.**

## 3. Systematic debugging

The four-step loop; write each step down (yes, literally — the discipline is the skill):

1. **Reproduce** — smallest deterministic repro. For API bugs: a `.http` file or curl line. For editor bugs: numbered steps + which tab.
2. **Localize** — binary-search the trace you learned in Module 00. Correlation ID from the error response → Serilog lines → which layer said what. The eight-stop autosave trace is your map: is the wrong thing already wrong at the controller? The handler? The SQL?
3. **Hypothesize → falsify** — one hypothesis, one experiment that could *disprove* it. "Let me just try…" is how afternoons die.
4. **Fix at the cause, then widen** — after fixing, ask: where else does this pattern live? (K1's wildcard-key mistake and K9's dual sort-key generators are both "pattern, not instance" bugs.)

**Guided hunt (do this one for real):** open one page in two browser tabs. Tab A: edit block 1. Within half a second, Tab A: edit block 2. Wait. Reload. Block 1's edit is gone. Debug it with the loop above — network tab, API logs, then `BlockEditor.tsx` — and write the localization trail in your notebook *before* reading the K4 answer again. You know the destination; the exercise is the route.

## 4. Performance thinking

Rule one: **measure, never vibe.** The repo registers OpenTelemetry tracing but exports nothing, so your measuring tools are EF Core's SQL log (enable it as described in Module 02), timings from Serilog request logging, and `EXPLAIN ANALYZE` via `docker exec ... psql`.

Reason through these, prediction first, measurement second:

- **Query count:** cold-cache `GetPageAccessAsync` on a page 6 levels deep — how many round-trips? (Count from the code; then verify by watching the logs.) What does the Redis cache change about the p50 vs. the p99?
- **The search query:** `to_tsvector('english', coalesce(b."Content"::text, ''))` computed per row per query (`PostgresSearchService.cs:20`). The migration already created `ix_blocks_content_fts` on `to_tsvector('english', "Content"::text)` (`InitialCreate.cs:97`). **Goal:** prove whether the planner uses it. **Check:** run `EXPLAIN ANALYZE` on the search SQL with ~10k seeded blocks and look for `Bitmap Index Scan on ix_blocks_content_fts`. Because the query wraps the column in `coalesce(...)`, the expressions don't match, so expect a sequential scan. Then drop the `coalesce` (the column is `not null`) in a scratch query and compare. Harder follow-up: what *write-path* cost does that GIN index add to every autosave?
- **Payload shape:** `GET /pages/{id}` returns every block on the page. At what page size does this hurt, and what's the fix (pagination? virtualized rendering? both?) — and which is the *actual* bottleneck, transfer or render?
- **The snapshot job:** each of ≤100 pages issues 2+ queries in a loop. Batch-friendly rewrite?

Anti-lesson from Module 04's R3 still applies: `BuildTree`'s O(n²) is fine at n=200. Performance work without a measured problem and a target number is cosplay.

## 5. Security checklist (apply, don't recite)

Walk OWASP-style categories against *this* code and record findings in a risk register in your notebook (one row per finding: risk, evidence `file:line`, likelihood, impact, proposed fix):

- **Broken access control** — the #1 web risk, and this repo's #1 risk: K1 (revocation delayed by dead invalidation code) and K8 (authz applied after pagination). Add: does `GetPageQuery` check access? Does every `Pages/` command? Audit all of them; make a table. Any handler missing an `EnsurePageAccessAsync` is a finding. **Check** your table has at least this one: `GetPageTreeQueryHandler` (`Workspaces/GetPageTreeQuery.cs:16`) only calls `EnsureWorkspaceRoleAsync`, then returns every non-deleted page in the workspace. A member whose explicit `PagePermission` on a page is `None` still sees that page's title in the sidebar, even though `GetPageQuery` returns 403 for it.
- **Injection** — `FromSqlInterpolated` parameterizes; confirm no string-concatenated SQL exists anywhere (`grep FromSqlRaw`).
- **Auth weaknesses** — K7's 404-vs-401 and timing oracle; JWT is HMAC with a key from config — what stops a default/weak key in production? Where *should* that key live?
- **Secrets & storage** — refresh tokens hashed at rest: good. Access token in `localStorage`: XSS-readable; enumerate what an injected script could do, and what httpOnly-cookie auth would change (and cost — CSRF handling).
- **Unvalidated JSONB** — block `Content` is arbitrary client JSON, stored and re-served to every collaborator. What sanitizes it before render? (Today the client renders text via inputs, but the moment someone adds an HTML/embed block type, this becomes stored XSS. Write the finding now.)
- **Transport & headers** — CORS is locked to configured origins with credentials; rate limits exist. What's missing? (CSP, HSTS…)

## 6. Observability & operations

- **Follow one request:** make an autosave fail (stop Postgres), grab the `correlationId` from the ProblemDetails response, find every log line for it. Time yourself; that's your MTTR floor. You'll hit a snag first: `CorrelationIdMiddleware.cs:14` pushes `CorrelationId` into the Serilog `LogContext`, but `Program.cs:22` uses `.WriteTo.Console()` with the default output template, which doesn't print properties. **Goal:** make the ID greppable. **Check:** after adding `{CorrelationId}` (or `{Properties}`) to a console `outputTemplate` locally, the ID from the response body appears on the request-log and error lines.
- **What you can't see:** no metrics endpoint, no dashboards, no Redis/Hangfire tracing. Design (on paper) the *four* golden signals for the autosave path: rate, errors, duration, saturation — and name the exact code point where each would be emitted.
- **Hangfire:** where do failed `PageSnapshotJob` runs go? Find Hangfire's tables in Postgres (`hangfire.*` schema) and its retry behavior. Who would notice a job that's been failing for a week? (Nobody. Write the finding.)
- **The operational drill:** kill Redis while the app runs. Predict: does the app fail, degrade, or hang on permission checks? Then do it. The answer to "what happens when the cache dies" should never be a surprise you meet in production.

## Checkpoint

Deliverables in your notebook / branches:

- [ ] The five tests written, with 2 intentionally still failing (specs for Module 06 tickets G2, G3).
- [ ] The FsCheck property test and its minimal counterexample.
- [ ] One completed debugging trail for the two-tab lost-edit hunt.
- [ ] One `EXPLAIN ANALYZE` before/after for a search index experiment.
- [ ] Handler-by-handler access-control audit table.
- [ ] Risk register in your notebook with at least 5 entries, each with `file:line` evidence.
