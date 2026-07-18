using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;
using NetNotion.Domain.Blocks;
using NetNotion.Domain.Pages;

namespace NetNotion.Application.Pages;

public sealed record RestorePageVersionCommand(Guid PageId, Guid VersionId) : IRequest;

public sealed class RestorePageVersionCommandHandler(IAppDbContext db, ICurrentUser currentUser, IPermissionService permissions) : IRequestHandler<RestorePageVersionCommand>
{
    public async Task Handle(RestorePageVersionCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        await permissions.EnsurePageAccessAsync(userId, request.PageId, PageAccess.Edit, cancellationToken);

        var page = await db.Pages.SingleOrDefaultAsync(x => x.Id == request.PageId && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Page not found.");
        var version = await db.PageVersions.SingleOrDefaultAsync(x => x.Id == request.VersionId && x.PageId == request.PageId, cancellationToken)
            ?? throw new NotFoundException("Page version not found.");

        var root = version.Snapshot.RootElement;
        page.Rename(root.GetProperty("page").GetProperty("Title").GetString() ?? "Untitled");

        var existing = await db.Blocks.Where(x => x.PageId == request.PageId).ToListAsync(cancellationToken);
        foreach (var block in existing)
        {
            block.SoftDelete(userId, DateTimeOffset.UtcNow);
        }

        foreach (var blockJson in root.GetProperty("blocks").EnumerateArray())
        {
            var block = new Block(
                page.Id,
                blockJson.GetProperty("ParentBlockId").ValueKind == JsonValueKind.Null ? null : blockJson.GetProperty("ParentBlockId").GetGuid(),
                (BlockType)blockJson.GetProperty("Type").GetInt32(),
                JsonDocument.Parse(blockJson.GetProperty("Content").GetRawText()),
                blockJson.GetProperty("SortKey").GetString() ?? "U");
            db.Blocks.Add(block);
        }

        page.TouchVersion();
        await db.SaveChangesAsync(cancellationToken);
    }
}
