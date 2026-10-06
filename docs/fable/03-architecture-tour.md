# 03 — Architecture Tour: Why the Code Is Shaped Like This

Goal: move from "I know where things are" to "I know why they're there, what it costs, and where the shape is already cracking." A junior knows the rules; a senior knows which rules are load-bearing. This module merges boundaries/layers, data model, auth/permissions, side effects & reliability, the pattern catalog, and — most importantly — the honest critique.

## 1. Boundaries and layers

The four projects encode one decision: **business logic must be expressible without HTTP or SQL.**

- `Domain` — entities, invariants, zero dependencies. `Page.Rename` trims and defaults to "Untitled" *here*, so every caller gets that rule for free.
- `Application` — use cases against interfaces (`IAppDbContext`, `IPermissionService`, `ITokenService`, `IClock`, `ICurrentUser`). Note `IClock`: time is injected precisely so tests can freeze it.
- `Infrastructure` — the interfaces made real: EF Core, Redis, Hangfire, JWT, BCrypt, raw SQL search.
- `Api` — HTTP in, MediatR through, ProblemDetails out.

**Where the boundary is honest:** handlers throw domain-ish exceptions and know nothing about status codes; `ExceptionHandlingMiddleware` owns that translation in one place.

**Where the boundary leaks (find these yourself before reading on):**

- `IAppDbContext` exposes `DbSet<T>` — Application code writes EF-specific LINQ (`SingleOrDefaultAsync`, `!x.IsDeleted` filters everywhere). The "port" is really "EF Core, but behind a name." That's a *pragmatic* leak: a full repository layer would cost more than it returns at this size, but you should be able to say what was traded away (swappable persistence, in-memory unit tests without EF).
- Soft-delete filtering is a *convention* (`!x.IsDeleted` repeated in every query), not a mechanism (EF global query filters). Conventions rot; count the query sites and imagine the one someone forgets.
- `BatchBlockMutationsCommandHandler` (line 65) and `RestorePageVersionCommandHandler` (line 31) call `DateTimeOffset.UtcNow` directly for soft deletes, while `TrashPageCommand` and the auth handlers use `IClock`. Small inconsistency, real lesson: an abstraction that isn't enforced everywhere protects you nowhere.

## 2. The data model

Three trees and a ledger:

- **Workspace → Pages** (tree via `ParentPageId`, ordered by `SortKey`)
- **Page → Blocks** (tree via `ParentBlockId`, ordered by `SortKey`, content in JSONB)
- **Page → PagePermissions** (overrides resolved by walking *up* the page tree)
- **PageVersions** — an append-only ledger of JSONB snapshots (the "ledger" pattern: never update, only add and restore-from)

Design decisions worth being able to defend in an interview:

1. **JSONB block content vs. a table per block type.** Chosen: JSONB. Wins: new block types without migrations; snapshot/restore is trivial serialization. Costs: no schema enforcement (a `Todo` block with no `checked` field is representable), awkward querying, and search must scan JSON text. The stretch doc ([stretch-considerations](../stretch-considerations.md)) proposes a `BlockContent` schema registry precisely because this cost compounds.
2. **Fractional index strings vs. integer positions.** Chosen: fractional. Wins: insert-between without renumbering; concurrent inserts by different users usually don't conflict. Costs: keys grow over time; correctness depends on a subtle invariant in `FractionalIndex.Between`; and note the client sometimes sidesteps it — `BlockEditor.createBlock` generates a *random* 12-char sortKey rather than calling anything fractional. Two generators, one invariant, zero enforcement. Smell it.
3. **Two concurrency mechanisms.** Pages and blocks both get `xmin` (database-level, throws `DbUpdateConcurrencyException` on writers that overlap in time, which surfaces as a 500). Blocks *also* get an application-level `Version` counter that the batch endpoint uses only to *report* `hadConflicts` for edits made from a stale read — last write still wins. That's a deliberate autosave choice (typing shouldn't hard-fail), but the enforcement gap in `Block.Update` (it accepts `expectedVersion` and ignores it) means the "advisory" behavior is the only possible behavior. Decide for yourself whether that's design or accident — then check Module 06, where you'll make it real.

## 3. Validation, auth, and permissions — the three gates

Every write passes three distinct gates, in order, and it matters which gate rejects:

1. **Shape** (FluentValidation, 400): "is this request even well-formed?" — `BatchBlockMutationsCommandValidator`: ≤100 mutations, idempotency key present.
2. **Identity** (JWT middleware + `ICurrentUser`, 401/403): "who are you?" — HMAC-signed access token; refresh tokens are random 64-byte secrets stored *hashed* (SHA-256) with 30-day expiry and rotation-on-use in `RefreshTokenCommand`. Know why hashing refresh tokens matters: a database leak must not hand out live sessions.
3. **Authorization** (`PermissionService`, 403): "may *you* do *this* to *that*?" — workspace role → base access (`Owner/Admin→FullAccess`, `Member→Edit`, `Guest→View`), then walk ancestors for the nearest explicit `PagePermission` override, cache the verdict in Redis for 5 minutes.

Study `PermissionService.GetPageAccessAsync` until you can reproduce it on a whiteboard — it's the security kernel of the app. Then note its two costs: the ancestor walk is one query per level (N+1 on deep trees, mitigated by the cache), and *overrides can lower as well as raise* access — an explicit `View` on a page beats your workspace `Edit`. Is that a feature (lockable subtrees) or a bug? The code doesn't say. Good architecture would.

And one thing to verify with your own eyes, because it's the module's best lesson in "the code compiles, therefore nothing": read `InvalidatePageAccessAsync`. It calls `cache.RemoveAsync("page-access:*:{pageId}")`. `IDistributedCache` has no wildcard semantics — that removes a key literally named with an asterisk, i.e., **invalidation does nothing**, and permission changes take up to 5 minutes (the TTL) to be observed. Nobody planted this for you; it shipped.

## 4. Side effects, async, and reliability

- **Transactions:** one `SaveChangesAsync` per handler = one transaction per use case. The batch mutation endpoint is the showcase: all-or-nothing across ≤100 operations.
- **Background work:** Hangfire (Postgres-backed) runs `PageSnapshotJob` hourly (registered in `Program.cs`). Read the job with reliability eyes: it processes `Take(100)` pages ordered by **title**. A workspace with 5,000 pages snapshots the same alphabetically-first 100 candidates every hour; pages named "Zebra migration plan" may *never* be snapshotted. Also: snapshots created by the job carry `Guid.Empty` as the author. Both are Module 06 tickets.
- **Idempotency:** the batch endpoint demands an `IdempotencyKey` and then never reads it. The client retrying a timed-out save can double-apply creates. The validator creates the *impression* of a guarantee the handler doesn't provide — arguably worse than no key at all, and the subject of ticket S1 in Module 06.
- **Rate limiting & backpressure:** fixed-window per-IP. Sufficient for a demo; think through the two classic failure modes (burst at window edges; shared IP behind proxies/NAT).
- **Observability:** correlation ID minted first in the pipeline, echoed into ProblemDetails, so a user-reported error can be grepped in Serilog output. OpenTelemetry tracing is registered for ASP.NET Core and EF Core (`Program.cs:70-72`) but no exporter is configured, so the spans are never sent anywhere. What's missing: an exporter, metrics, and any tracing of Redis or Hangfire. Where would you look first if autosave "felt slow" in production and traces showed nothing? Write your answer down before Module 05 gives you a method.

## 5. Pattern catalog (spot on sight)

| Pattern | Instance here | One-line "why" |
|---|---|---|
| Vertical slice / CQRS-lite | one file per use case in `Application/` | feature = greppable unit |
| Pipeline behavior | `ValidationBehavior` | cross-cutting concern without repetition |
| Ports & adapters | `Abstractions/` + `Infrastructure/` | business logic testable in isolation |
| Rich domain entity | `Page.Rename`, private setters | invariants live with data |
| Exception-to-status mapping | `ExceptionHandlingMiddleware` | handlers stay HTTP-free |
| Snapshot / memento | `PageVersion` | history & restore without event sourcing |
| Soft delete | `SoftDeletableEntity` | trash/restore, at query-discipline cost |
| Cache-aside | `PermissionService` + Redis | read-heavy check, tolerable staleness |
| Fractional indexing | `FractionalIndex` | reorder without renumber |
| Unit of work | `SaveChangesAsync` once per handler | atomicity per use case |

## 6. Critique drills (the actual skill)

For each claim below, spend 30 minutes with the code, then write a verdict — **agree / disagree / it depends** — with evidence (file + behavior), a concrete failure scenario, and what you'd change. No fence-sitting: "it depends" requires you to name what it depends on.

1. "MediatR is unjustified indirection at this codebase's size; plain service classes would be clearer."
2. "The advisory-only conflict handling for blocks is the right call for an autosave editor."
3. "Permission results should not be cached at all until invalidation actually works."
4. "JSONB content without a schema registry is technical debt that blocks the next three features." (Read the stretch doc first.)
5. "`GetPageTreeQueryHandler.BuildTree` being O(n²) is irrelevant and optimizing it would be malpractice."
6. "Search post-filtering results through per-page permission checks is a correctness feature worth its performance cost." (Read `PostgresSearchService` — note it fetches `pageSize * 2` rows as a heuristic and can return short pages.)

## Checkpoint

Write a one-page **Architecture Decision Review**: pick the decision in this codebase you'd most want to revisit, steelman the original choice, present the failure evidence, propose the smallest change that fixes it, and name what new problem your fix introduces. That last section is the one that gets read in real design reviews.
