# Stretch Considerations

The initial implementation leaves these stretch items out on purpose: real-time multi-user editing presence with SignalR cursors, page templates, and CSV/Markdown export.

## Real-Time Presence

Add a `NetNotion.Realtime` hub in the API with SignalR groups per page, for example `page:{pageId}`. The hub should enforce the same server-side `IPermissionService` checks used by REST endpoints before allowing a user to join a page group. Presence payloads should stay ephemeral: user id, display name, cursor block id, selection range, color, and last-seen timestamp. Redis backplane support would be needed before horizontal scaling.

If this had been considered from the start, block mutation responses would include a richer operation log and monotonically increasing page operation sequence. That would make it easier to broadcast accepted patches to other clients and distinguish persisted document changes from transient cursor messages.

## Page Templates

Templates can reuse the existing `PageVersion` snapshot shape. Add `PageTemplate` with workspace scope, title, description, icon, category, and snapshot JSONB. Creating a page from a template would deserialize the template blocks and insert them with fresh ids and sort keys.

If planned from day one, snapshots and templates would share a named domain service for clone/restore logic instead of the current restore handler doing direct JSON traversal.

## CSV and Markdown Export

Markdown export should traverse the page block tree and render each block type through a dedicated renderer. CSV export is best limited to table-like or list-like page content unless a future table block is added. Export jobs should run in Hangfire because large workspaces may produce large files; generated artifacts can be stored in object storage with signed download URLs.

If planned earlier, block content JSON schemas would be versioned per block type and validated centrally. That would make export renderers safer, especially when older block payloads exist in version history.

## Architectural Changes Worth Making First

- Introduce a `BlockContent` schema registry so editing, rendering, search indexing, templates, and export all agree on typed JSON shapes.
- Store accepted block mutations in an append-only `PageOperation` table for real-time fanout, auditability, and better conflict diagnostics.
- Add a background search indexer instead of reading live block JSON for every FTS query.
- Add object storage abstractions for exported files before wiring CSV/Markdown export.
