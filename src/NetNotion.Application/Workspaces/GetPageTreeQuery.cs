using MediatR;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;

namespace NetNotion.Application.Workspaces;

public sealed record GetPageTreeQuery(Guid WorkspaceId) : IRequest<IReadOnlyList<PageTreeItemDto>>;

public sealed class GetPageTreeQueryHandler(IAppDbContext db, IPermissionService permissions, ICurrentUser currentUser)
    : IRequestHandler<GetPageTreeQuery, IReadOnlyList<PageTreeItemDto>>
{
    public async Task<IReadOnlyList<PageTreeItemDto>> Handle(GetPageTreeQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        await permissions.EnsureWorkspaceRoleAsync(userId, request.WorkspaceId, cancellationToken);

        var pages = await db.Pages
            .Where(x => x.WorkspaceId == request.WorkspaceId && !x.IsDeleted)
            .OrderBy(x => x.SortKey)
            .Select(x => new FlatPageTreeItem(x.Id, x.ParentPageId, x.Title, x.SortKey, x.IsFavorite))
            .ToListAsync(cancellationToken);

        return BuildTree(pages, null);
    }

    private static IReadOnlyList<PageTreeItemDto> BuildTree(IReadOnlyList<FlatPageTreeItem> pages, Guid? parentId)
        => pages
            .Where(x => x.ParentPageId == parentId)
            .OrderBy(x => x.SortKey)
            .Select(x => new PageTreeItemDto(x.Id, x.ParentPageId, x.Title, x.SortKey, x.IsFavorite, BuildTree(pages, x.Id)))
            .ToList();

    private sealed record FlatPageTreeItem(Guid Id, Guid? ParentPageId, string Title, string SortKey, bool IsFavorite);
}
