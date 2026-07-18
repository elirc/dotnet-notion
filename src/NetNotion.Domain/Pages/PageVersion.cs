using System.Text.Json;
using NetNotion.Domain.Common;

namespace NetNotion.Domain.Pages;

public sealed class PageVersion : AuditableEntity
{
    private PageVersion() { }

    public PageVersion(Guid pageId, long pageVersion, JsonDocument snapshot, string reason, Guid createdById)
    {
        PageId = pageId;
        Version = pageVersion;
        Snapshot = snapshot;
        Reason = string.IsNullOrWhiteSpace(reason) ? "Snapshot" : reason.Trim();
        SnapshotCreatedById = createdById;
    }

    public Guid PageId { get; private set; }
    public long Version { get; private set; }
    public JsonDocument Snapshot { get; private set; } = JsonDocument.Parse("{}");
    public string Reason { get; private set; } = string.Empty;
    public Guid SnapshotCreatedById { get; private set; }
}
