using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetNotion.Domain.Pages;
using NetNotion.Infrastructure.Persistence;

namespace NetNotion.Infrastructure.Background;

public sealed class PageSnapshotJob(AppDbContext db, ILogger<PageSnapshotJob> logger)
{
    public async Task CreatePeriodicSnapshotsAsync(CancellationToken cancellationToken = default)
    {
        var cutoff = DateTimeOffset.UtcNow.AddHours(-12);
        var pages = await db.Pages
            .Where(x => !x.IsDeleted)
            .OrderBy(x => x.Title)
            .Take(100)
            .ToListAsync(cancellationToken);

        foreach (var page in pages)
        {
            var hasRecentSnapshot = await db.PageVersions.AnyAsync(x => x.PageId == page.Id && x.CreatedAt >= cutoff && x.Version == page.Version, cancellationToken);
            if (hasRecentSnapshot)
            {
                continue;
            }

            var blocks = await db.Blocks
                .Where(x => x.PageId == page.Id && !x.IsDeleted)
                .OrderBy(x => x.SortKey)
                .Select(x => new { x.Id, x.ParentBlockId, x.Type, x.Content, x.SortKey, x.Version })
                .ToListAsync(cancellationToken);
            var snapshot = JsonSerializer.SerializeToDocument(new
            {
                page = new { page.Id, page.Title, page.ParentPageId, page.SortKey, page.Version },
                blocks
            });
            db.PageVersions.Add(new PageVersion(page.Id, page.Version, snapshot, "Periodic snapshot", Guid.Empty));
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Periodic page snapshots completed for {Count} pages", pages.Count);
    }
}
