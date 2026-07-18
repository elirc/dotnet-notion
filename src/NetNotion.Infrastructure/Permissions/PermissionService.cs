using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;
using NetNotion.Domain.Pages;
using NetNotion.Domain.Workspaces;
using NetNotion.Infrastructure.Persistence;

namespace NetNotion.Infrastructure.Permissions;

public sealed class PermissionService(AppDbContext db, IDistributedCache cache) : IPermissionService
{
    public async Task<PageAccess> GetPageAccessAsync(Guid userId, Guid pageId, CancellationToken cancellationToken)
    {
        var cacheKey = $"page-access:{userId}:{pageId}";
        var cached = await cache.GetStringAsync(cacheKey, cancellationToken);
        if (Enum.TryParse<PageAccess>(cached, out var parsed))
        {
            return parsed;
        }

        var page = await db.Pages.SingleOrDefaultAsync(x => x.Id == pageId, cancellationToken)
            ?? throw new NotFoundException("Page not found.");
        var workspaceRole = await db.WorkspaceMembers
            .Where(x => x.WorkspaceId == page.WorkspaceId && x.UserId == userId)
            .Select(x => (WorkspaceRole?)x.Role)
            .SingleOrDefaultAsync(cancellationToken);

        var inheritedAccess = workspaceRole switch
        {
            WorkspaceRole.Owner or WorkspaceRole.Admin => PageAccess.FullAccess,
            WorkspaceRole.Member => PageAccess.Edit,
            WorkspaceRole.Guest => PageAccess.View,
            _ => PageAccess.None
        };

        var currentPageId = (Guid?)pageId;
        while (currentPageId.HasValue)
        {
            var permission = await db.PagePermissions
                .Where(x => x.PageId == currentPageId.Value && x.UserId == userId)
                .Select(x => (PageAccess?)x.Access)
                .SingleOrDefaultAsync(cancellationToken);
            if (permission.HasValue)
            {
                inheritedAccess = permission.Value;
                break;
            }

            currentPageId = await db.Pages
                .Where(x => x.Id == currentPageId.Value)
                .Select(x => x.ParentPageId)
                .SingleOrDefaultAsync(cancellationToken);
        }

        await cache.SetStringAsync(cacheKey, inheritedAccess.ToString(), new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
        }, cancellationToken);

        return inheritedAccess;
    }

    public async Task EnsurePageAccessAsync(Guid userId, Guid pageId, PageAccess requiredAccess, CancellationToken cancellationToken)
    {
        var access = await GetPageAccessAsync(userId, pageId, cancellationToken);
        if (access < requiredAccess)
        {
            throw new ForbiddenException($"Page access '{requiredAccess}' is required.");
        }
    }

    public async Task EnsureWorkspaceRoleAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken)
    {
        var hasAccess = await db.WorkspaceMembers.AnyAsync(x => x.WorkspaceId == workspaceId && x.UserId == userId, cancellationToken);
        if (!hasAccess)
        {
            throw new ForbiddenException("Workspace membership is required.");
        }
    }

    public async Task InvalidatePageAccessAsync(Guid pageId, CancellationToken cancellationToken)
    {
        await cache.RemoveAsync($"page-access:*:{pageId}", cancellationToken);
    }
}
