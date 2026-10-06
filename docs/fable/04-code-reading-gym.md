# 04 — Code Reading Gym

Goal: build the muscle that separates fast engineers from slow ones — reading unfamiliar code accurately at speed, and *noticing* what's wrong before the debugger tells you. Every drill below uses real code from this repo. Several target defects that genuinely exist today; none were planted.

**Gym rules:** work on paper or in your notebook first. No running code until the drill says so. Time-box each drill. Answers are at the bottom in spoiler sections — earn them.

## Drill type 1: Annotation passes (20 min per file)

Read a file three times, with a different question each pass:

- **Pass 1 — What:** annotate each block of the file with a 5-word summary in the margin.
- **Pass 2 — Why:** for each decision (a default value, an ordering, a `break`), write why the author chose it.
- **Pass 3 — When it breaks:** for each line that touches external state (DB, cache, clock, network), write the failure you'd see if that dependency misbehaved.

Do this for, in order: `FractionalIndex.cs`, `PermissionService.cs`, `PageSnapshotJob.cs`, `client/src/components/BlockEditor.tsx`, `PostgresSearchService.cs`.

## Drill type 2: Trace tables (30 min each)

Execute the code in your head, tracking every variable, like a CPU with a pencil.

**T1 — FractionalIndex.** Complete the table for each call. Columns: `index`, `prevDigit`, `nextDigit`, `result` per loop iteration.

| Call | Your predicted return |
|---|---|
| `Between("A", "C")` | |
| `Between(null, null)` | |
| `Between("A", "B")` | |
| `Between("z", null)` | |
| `Between("A", "A0")` | ← do this one *very* carefully, then check it against the invariant: `prev < result < next` in ordinal string order |

**T2 — Permission resolution.** Workspace: Alice is `Member`. Page tree: `Root → Mid → Leaf`. Explicit permissions: `PagePermission(Mid, Alice, View)`. Trace `GetPageAccessAsync(alice, Leaf)` — cache empty. What access comes back? Now add `PagePermission(Leaf, Alice, FullAccess)` and trace again. Now answer: how many SQL queries did each trace issue?

**T3 — Batch mutation conflict flags.** Page version is 7. Client A saves with `clientPageVersion: 7`, one update with `expectedVersion: 3` against a block whose current version is 5. Walk `BatchBlockMutationsCommandHandler.Handle` line by line: what is `hadConflicts`? What does the block's content end up being? What page version returns? Now explain what the *user of client A* believes happened versus what happened.

## Drill type 3: Spot-the-defect katas (these are real)

For each kata: find the defect, state the user-visible symptom, write the failing scenario as a numbered reproduction, and sketch the minimal fix. 45 minutes each, tops.

- **K1 — The invalidation that isn't.** `PermissionService.InvalidatePageAccessAsync`. What does this method actually do to Redis, and what's the user-visible consequence when an admin revokes someone's access to a page?
- **K2 — The ignored promise.** `Block.Update(type, content, expectedVersion)`. Read the signature, then the body. Then read its caller in the batch handler. What contract does the signature advertise that the implementation doesn't honor?
- **K3 — The polite validator guarding an empty vault.** `BatchBlockMutationsCommandValidator` insists `IdempotencyKey` is non-empty (client dutifully sends `crypto.randomUUID()`). Trace the key through the handler. Now describe what happens when the client times out and retries a batch containing a `create`.
- **K4 — One timer, many blocks.** `BlockEditor.tsx`, `updateBlock`. Where does the debounce timer live? User types in block 1, then 400 ms later types in block 2. What happens to block 1's edit? When (if ever) does it reach the server?
- **K5 — The alphabetical favorites.** `PageSnapshotJob.CreatePeriodicSnapshotsAsync`. Which pages can never be snapshotted, and under what condition? Secondary find: who is recorded as the author of periodic snapshots?
- **K6 — The wrong status code.** Send `{"operation": "duplicate", ...}` in a batch mutation. What HTTP status does the client receive, why, and what should it be? (Chain: handler → middleware mapping.)
- **K7 — Login tells secrets.** `LoginCommand.Handle`. Two issues, one obvious, one subtle: (a) what status code does a wrong password produce, and is that the right one? (b) compare the *work done* between "email not found" and "password wrong" — what could a patient attacker measure?
- **K8 — Search that shortchanges.** `PostgresSearchService.SearchPagesAsync` fetches `pageSize * 2` candidates, then filters by permission. Construct a scenario where a user gets 3 results and a "no more results" experience while 40 readable matches exist.
- **K9 — Two sort-key dialects.** Compare how sort keys are made in `CreatePageCommand` / `FractionalIndex` versus `BlockEditor.createBlock` on the client. What invariant does the client-side generator ignore, and what's the worst-case symptom in the editor?

## Drill type 4: Contrast reading (fake vs. real)

Below is a *plausible rewrite* of permission resolution the way many juniors would first write it. List every behavioral difference from the real `PermissionService.GetPageAccessAsync` — there are at least four.

```csharp
public async Task<PageAccess> GetPageAccessAsync(Guid userId, Guid pageId, CancellationToken ct)
{
    var permission = await db.PagePermissions
        .Where(x => x.PageId == pageId && x.UserId == userId)
        .Select(x => (PageAccess?)x.Access)
        .SingleOrDefaultAsync(ct);
    if (permission.HasValue) return permission.Value;

    var page = await db.Pages.SingleAsync(x => x.Id == pageId, ct);
    var role = await db.WorkspaceMembers
        .Where(x => x.WorkspaceId == page.WorkspaceId && x.UserId == userId)
        .Select(x => (WorkspaceRole?)x.Role)
        .SingleOrDefaultAsync(ct);

    return role switch
    {
        WorkspaceRole.Owner or WorkspaceRole.Admin => PageAccess.FullAccess,
        WorkspaceRole.Member => PageAccess.Edit,
        _ => PageAccess.None
    };
}
```

## Drill type 5: Review katas

Practice reviewing as if these arrived as PRs. Write your review comments before checking answers: each one names the risk, points at a line, and proposes a concrete alternative.

**R1.** A PR changes `Page.Rename` to `Title = title;` "because the trimming logic belongs in the validator." Approve or request changes? Consider: how many commands can rename a page, today and later?

**R2.** A PR "fixes performance" by adding `.AsNoTracking()` to the page query in `BatchBlockMutationsCommandHandler`. What breaks, and why is the answer invisible in the diff itself?

**R3.** A PR replaces the recursive `BuildTree` in `GetPageTreeQueryHandler` with a dictionary-grouped O(n) version, 40 lines, with a comment "10x faster." What do you ask for before approving? (Hint: what's n, and what does the benchmark not show?)

---

## Answers (read only after attempting)

<details><summary><strong>T1 / K9 — FractionalIndex</strong></summary>

`Between("A","C")` → `"B"`. `Between(null,null)` → `"U"` (midpoint of 0..61). `Between("A","B")` → `"AU"` (adjacent digits: copy prev digit, then midpoint below next level). `Between("z", null)` → `"zU"`. **`Between("A","A0")` → `"A0U"` — which is ordinally *greater* than the upper bound `"A0"`. The invariant breaks** when `next` extends `prev` with the alphabet's lowest digit(s): the loop copies digits until it finds a gap, but every copied digit came from `prev`, and past `next`'s prefix there is no room below `'0'`. Whether keys like `"A0"` can arise from this generator alone is a great property-testing question (Module 05). K9: the client's `createBlock` generates random hex strings as sort keys (`crypto.randomUUID().replaceAll('-', '').slice(0, 12)`, `BlockEditor.tsx:60`) — no `Between` at all — so new blocks land in arbitrary order relative to siblings rather than at the intended position, and mixing dialects makes future key-generation assumptions unsafe. Second-order find: the client's `toTree` sorts siblings with `a.sortKey.localeCompare(b.sortKey)` (`BlockEditor.tsx:127`), which is locale-aware, not ordinal. Base62 keys mix upper and lower case, and ordinal order puts `"B"` before `"a"` while `localeCompare` typically puts `"a"` first, so the client can display blocks in a different order from the one `Between` reasons about.
</details>

<details><summary><strong>T2 — Permission traces</strong></summary>

Trace 1: base access `Edit` (Member). Walk: Leaf (no explicit) → query parent → Mid has `View` → **View wins, breaks**. Overrides *lower* access here. Trace 2: Leaf has `FullAccess` → returns immediately at the first level. SQL query counts (cache cold, from `PermissionService.cs:22-54`): trace 1 = 1 (page) + 1 (member role) + 1 (Leaf permission) + 1 (Leaf's parent id) + 1 (Mid permission) = **5**; trace 2 = page + role + Leaf permission = **3**. Plus one Redis GET before and one SET after, in both. A page *d* levels deep with no override anywhere costs 2 + 2*d* queries — linear in depth, the N+1.
</details>

<details><summary><strong>T3 / K2 — Advisory conflicts</strong></summary>

The page check is *not* a conflict: `request.ClientPageVersion < page.Version` is `7 < 7`, false (line 38). The block check is: `expectedVersion` 3 < current 5, so line 53 sets `hadConflicts = true`. Then `Block.Update` ignores `expectedVersion` entirely and overwrites content (block version becomes 6). `page.TouchVersion()` makes the returned page version **8**. Client A's text wins; whatever another client wrote at versions 4–5 is gone. The UI shows "Saved with newer remote changes," which the user reads as "my save is fine." Last-write-wins with a polite label.
</details>

<details><summary><strong>K1</strong></summary>
`IDistributedCache.RemoveAsync` takes a literal key. `"page-access:*:{pageId}"` removes a key that was never written. Net effect: permission revocation takes up to 5 minutes (TTL) to be enforced, and the "invalidate" call is dead code that *reads* as if it works. Fixes: per-user invalidation keys, a version-stamped key scheme (`page-access:v{n}:…` bumping n), or dropping to a Redis client that supports SCAN+DEL — each with different costs.
</details>

<details><summary><strong>K3</strong></summary>
The key is validated, then never stored or checked. A timed-out-then-retried batch re-applies every mutation: updates are idempotent-ish (same content), but `create` duplicates blocks. Fix requires persistence: store processed keys (with response) per page, return the recorded response on replay. Module 06, ticket S2.
</details>

<details><summary><strong>K4</strong></summary>
The timer is stored on the `updateBlock` function object itself — one timer for the whole editor. Block 2's keystroke clears block 1's pending save. Block 1's text survives only in `draftBlocks` and reaches the server only if block 1 is edited again (or another save's `invalidateQueries` doesn't clobber it first — which it will, restoring server text and silently dropping the edit). Fix: per-block timers (a `Map<blockId, timer>`), or better, accumulate dirty blocks and flush one batch — which is what the batch endpoint was designed for.
</details>

<details><summary><strong>K5</strong></summary>
`OrderBy(Title).Take(100)`: with >100 pages, alphabetically-late pages are never candidates. Author of periodic snapshots is `Guid.Empty`, which any "created by" UI will render as nobody/crash. Fix ordering by "least recently snapshotted" or paginate through all pages.
</details>

<details><summary><strong>K6</strong></summary>
Unknown operation throws `InvalidOperationException`, which `ExceptionHandlingMiddleware` maps to **409 Conflict**. The client's autosave shows the conflict/error path for what is a malformed request (should be 400 — put the operation whitelist in the validator).
</details>

<details><summary><strong>K7</strong></summary>
(a) Wrong password throws `NotFoundException` → **404**; convention is 401 for failed authentication (the identical message text is good — the status code is the wart, and clients keying on 404 will misbehave). (b) Unknown email skips BCrypt verification entirely; BCrypt is deliberately slow, so response-time difference reveals whether an email is registered. Mitigation: verify against a dummy hash on the not-found path.
</details>

<details><summary><strong>K8</strong></summary>
User is a Guest with access to few pages; query matches 43 pages in the workspace but the first `pageSize * 2` by title include only 3 readable ones. The loop exhausts candidates and returns 3. Page 2 would re-run the same heuristic with a different offset — results can repeat or skip. Root cause: authorization applied after pagination. Real fix: push readable-page filtering into the query, or index permissions for search.
</details>

<details><summary><strong>Contrast reading</strong></summary>
Differences: (1) no ancestor walk — permissions on parents don't inherit; (2) explicit-permission check happens *before* computing the role but only for the exact page, so a Mid-level override never applies to Leaf; (3) Guest role is folded into `None` (real code gives `View`); (4) no cache — every check hits the DB, but also: no stale-permission window and no broken invalidation. (5) bonus: `SingleAsync` on a missing page throws `InvalidOperationException`, which `ExceptionHandlingMiddleware` maps to **409 Conflict**, where the real code throws `NotFoundException` (404). Noticing that the "wrong" version has one *better* property (no cache staleness) is the point of contrast reading.
</details>

<details><summary><strong>Review katas</strong></summary>
**R1:** Request changes. `RenamePageCommand` is validated, but `CreatePageCommand` also constructs pages (via `Rename` in the constructor), and future callers won't remember the validator. Invariants in the entity protect every path; validators protect one. **R2:** `AsNoTracking` means `page.TouchVersion()` mutates an untracked object — the version bump silently never persists, and `hadConflicts` degrades for every future client. Nothing in the diff shows this; you need the mental model of the change tracker (Module 02). **R3:** Ask for n (sibling counts in real workspaces), the benchmark method, and whether the recursion was ever measured as a problem. Correct-but-unmotivated optimization adds 40 lines of review surface for a tree that's typically dozens of nodes. The senior move is asking "what problem does this solve?" before "is this code good?"
</details>

## Checkpoint

Your notebook contains: 5 annotated files, 3 completed trace tables, 9 kata write-ups (symptom + repro + fix sketch), and 3 review comments. Bring K1–K4 with you: they become your first tickets in [Module 06](06-practice-tickets.md).
