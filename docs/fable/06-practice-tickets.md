# 06 — Practice Tickets

Goal: ship. These are written as real tickets — user story, acceptance criteria, hints, and a definition of done — graduated from "first week" to "senior design project." Most fix defects you *personally verified* in Modules 04–05; that's deliberate. Fixing a bug you found teaches ownership; implementing a spec teaches delivery; designing a feature teaches judgment. You'll do all three.

**Definition of done for every ticket:** failing test first where feasible → smallest fix → all tests green → self-review the diff line by line → PR description (what changed, why, how you verified it, what you deliberately left out) → demo it running.

---

## Tier 1 — Good first tickets (½–1 day each)

### G1 · Todo checkboxes can't be checked
**Story:** As a user I can toggle a Todo block's checkbox and it persists.
**Now:** `BlockInput` in `BlockEditor.tsx` renders the checkbox `readOnly`.
**Accept:** clicking toggles immediately; survives reload; goes over the existing batch-mutation `update` op (content gains/flips `checked`); no new endpoint.
**Hints:** the text-change path in `updateBlock` is your template. Mind K4 — don't route the toggle through the shared debounce timer and lose it.

### G2 · Unknown block operation returns 409
**Story:** A malformed batch request gets a 400 with a clear message, not a Conflict.
**Now:** unknown `operation` throws `InvalidOperationException` → middleware maps to 409 (kata K6). Your failing integration test from Module 05 is the spec.
**Accept:** operation validated in `BatchBlockMutationsCommandValidator` against the known set; 400 with the offending value named; handler's `default` arm becomes unreachable-but-kept.
**Stretch:** audit other `InvalidOperationException` throws in Application — are any of them *real* conflicts?

### G3 · Wrong password returns 404
**Story:** Failed login returns 401 without revealing whether the email exists.
**Now:** `LoginCommand` throws `NotFoundException` for both cases (kata K7).
**Accept:** 401 both paths, identical body; middleware gains an explicit mapping (you'll need a new exception type — `AuthenticationFailedException` — keep `NotFoundException` meaning "resource"); tests for both paths.
**Stretch:** blunt the timing oracle — run BCrypt against a fixed dummy hash when the user doesn't exist. Measure before/after with a few hundred requests.

### G4 · Periodic snapshots have no author
**Story:** Version history shows "System" for periodic snapshots instead of a blank/crash.
**Now:** `PageSnapshotJob` writes `Guid.Empty` as creator.
**Accept:** decide and implement one honest representation (nullable author + label, or a seeded system user) and defend the choice in the PR; `VersionPanel.tsx` renders it.

### G5 · Favorites exist in the domain but nowhere else
**Story:** As a user I can star a page in the sidebar and see favorites float to a section on top.
**Now:** `Page.ToggleFavorite` and `IsFavorite` flow through the tree DTO, but no endpoint or UI calls them.
**Accept:** new `PATCH /pages/{id}/favorite` slice (command + validator + handler, one file, matching house style); permission: requires at least `View`? You decide and justify; sidebar shows a Favorites group.
**This is the "learn the vertical-slice dance" ticket — you touch every layer once, ~30 lines total.**

---

## Tier 2 — Mid-level tickets (2–5 days each)

### M1 · Fix the shared debounce timer (the lost-edit bug)
**Spec:** kata K4 + your Module 05 debugging trail.
**Accept:** rapid edits across multiple blocks all persist; single batch per flush window (use the batch endpoint as designed: accumulate dirty blocks, flush once); `hadConflicts` handling preserved; a component test (introduce Vitest + Testing Library — you're setting frontend-test precedent for the repo, name it in the PR).
**Trap to avoid:** per-block timers "work" but N dirty blocks → N requests → N invalidations racing each other. The accumulate-and-flush design is the real fix; say why in the PR.

### M2 · Enforce block versions (opt-in conflict rejection)
**Spec:** kata K2. `Block.Update` must honor `expectedVersion`.
**Accept:** stale `expectedVersion` → that mutation is rejected; batch response grows a per-mutation outcome list (`applied` / `conflicted` with server content+version) so the client can merge; editor surfaces a real conflict state instead of silently losing text; existing advisory `hadConflicts` preserved for compatibility.
**Design constraint (the actual lesson):** autosave must not hard-fail typing. All-or-nothing rejection of the whole batch is *wrong* here. Partial application changes the endpoint's contract — write the PR as if clients you don't control exist.

### M3 · Fix permission cache invalidation
**Spec:** kata K1. Revoking access must take effect promptly, not "within 5 minutes."
**Accept:** choose and implement one: (a) tracked key sets per page, (b) versioned key scheme (`page-access:{pageId}:v{n}:{userId}`, bump n to invalidate), or (c) targeted removal for the affected user when a `PagePermission` changes. Update *every* mutation site that changes effective permissions — enumerate them in the PR. Today only `UpsertPagePermissionCommandHandler` (`SharePageCommands.cs:43`) calls `InvalidatePageAccessAsync`. Two more triggers exist in the domain with no endpoint yet: `WorkspaceMember.ChangeRole` and `Page.Move` are never called from `Application/`. Your design must cover them for whoever wires those endpoints later. Integration test: revoke → next request 403.
**The subtle one:** page *move* changes ancestors, which changes inherited access for everyone. Did you catch it? The ticket is really "find all invalidation triggers," not "fix one method."

### M4 · Snapshot job fairness
**Spec:** kata K5.
**Accept:** every eligible page gets snapshotted within a bounded number of runs regardless of name or count; batching (no 2-queries-per-page loop); a log line with counts (candidates, snapshotted, skipped); decide idle-page behavior (unchanged `Version` shouldn't re-snapshot — verify the existing check actually ensures that).

### M5 · Client refresh-token flow
**Story:** Users stop getting silently logged out when the access token expires.
**Now:** the server has full rotation (`RefreshTokenCommand`) but `client/src/api/queries.ts` never calls it — check yourself: there's no refresh endpoint in the client at all.
**Accept:** on 401, `client.ts` attempts one refresh then replays the request; concurrent 401s share a single refresh (promise dedup); rotation respected (new refresh token stored); failed refresh → clean logout to `Login`.
**This ticket is 20% code, 80% edge cases. List them before coding: parallel requests, refresh racing logout, replay of non-idempotent requests…**

### M6 · Property-test and fix `FractionalIndex`
**Spec:** your FsCheck counterexample from Module 05 (the `Between("A","A0")`-family violation).
**Accept:** `Between` satisfies `prev < result < next` for all valid inputs, or throws a documented exception for impossible ones (`prev >= next`); property test in CI; document the key-format invariant in the XML doc comment; audit + fix the client's random-hex generator (K9) to keep one dialect — this half is a client change with its own test.

---

## Tier 3 — Senior build projects (1–3 weeks each; RFC first)

The RFC is one to two pages: problem, constraints, two or three options with trade-offs, the chosen option, rollout and rollback, and open questions.

### S1 · Real idempotency for batch mutations
Kata K3, done properly. Store processed keys with their response (where? a table? Redis with TTL? — trade off durability vs. cleanup), replay the stored response on duplicates, scope keys correctly (per page? per user?), decide expiry, and handle the nasty case: a retry arriving *while* the original is still executing. That last clause is the whole interview.

### S2 · Search that doesn't lie
Kata K8 + Module 05's `EXPLAIN ANALYZE` work. Precompute searchable text (indexer job or trigger) with a GIN index the query can actually use (Module 05 showed the existing `ix_blocks_content_fts` isn't); push permission filtering into the query (or maintain a readable-pages materialization); real ranking (`ts_rank`) and real snippets (`ts_headline`) instead of the hardcoded `1` and title-as-snippet; honest pagination. Ship with before/after benchmarks at 10k/100k blocks.

### S3 · Page templates
The stretch doc sketches it ([stretch-considerations](../stretch-considerations.md)): templates reuse the `PageVersion` snapshot shape. Your RFC must confront the doc's own warning — restore logic currently lives as JSON traversal inside a handler; extract the shared clone/restore domain service *first*, then build templates on it. Fresh IDs, fresh sort keys, permission model for who may create/instantiate templates.

### S4 · Operation log for real-time (foundation only)
From the stretch doc's "if planned from day one" regrets: introduce an append-only `PageOperation` table recording accepted block mutations with a monotonic per-page sequence. No SignalR yet — the project is the *write path*: sequence assignment under concurrency (`xmin`? serializable tx? sequence per page?), payload shape, retention. Success criterion: a follow-on engineer could build live sync on top without touching the batch handler again.

### S5 · Markdown export
Per-block-type renderers over the block tree, Hangfire job for large workspaces, artifact storage abstraction (the stretch doc's fourth prerequisite). Forces you through: JSONB payloads with no schema (S/K finding from Module 05 — old blocks in version history may have shapes today's code never writes), tree traversal order (sort-key dialects! M6 first), and job/UX coordination (how does the user get the file?).

---

## Refactor & design katas (interleave anytime, timeboxed to 2h)

- **Global soft-delete filter:** replace the repeated `!x.IsDeleted` with EF global query filters. What breaks? (Trash views need `IgnoreQueryFilters` — find every place.)
- **`IClock` consistency:** eliminate direct `DateTimeOffset.UtcNow` in Application. **Check:** `grep -rn "DateTimeOffset.UtcNow" src/NetNotion.Application` finds two sites today (`BatchBlockMutationsCommand.cs:65`, `RestorePageVersionCommand.cs:31`) and should find zero after. Then decide what to do about the two outside Application (`PageSnapshotJob.cs:13` and the `CreatedAt` default in `Domain/Common/AuditableEntity.cs:5`). Cheap kata, real principle.
- **Slice extraction:** `SharePageCommands.cs` holds multiple commands in one file against house style — split or justify.
- **Whiteboard-only:** how would you shard permission checks if page trees got 50 levels deep? Compare: closure table, materialized path, recursive CTE. No code — one page of trade-offs.

## Checkpoint

Tier 1 complete + two Tier 2 tickets merged (M1 and M3 recommended — they're the user-facing bug and the security bug) + one Tier 3 RFC written and defended with a mentor or peer. That's the portfolio: a real bug fix, a real security fix, and a real design document, all in one codebase you can now discuss for an hour without notes. For interviews, turn each into a two-minute story: the symptom, how you localized it, the fix, and the trade-off you accepted.
