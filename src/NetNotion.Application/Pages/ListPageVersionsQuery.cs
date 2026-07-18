using MediatR;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;
using NetNotion.Domain.Pages;

namespace NetNotion.Application.Pages;

public sealed record ListPageVersionsQuery(Guid PageId) : IRequest<IReadOnlyList<PageVersionDto>>;

public sealed class ListPageVersionsQueryHandler(IAppDbContext db, ICurrentUser currentUser, IPermissionService permissions) : IRequestHandler<ListPageVersionsQuery, IReadOnlyList<PageVersionDto>>
{
    public async Task<IReadOnlyList<PageVersionDto>> Handle(ListPageVersionsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        await permissions.EnsurePageAccessAsync(userId, request.PageId, PageAccess.View, cancellationToken);

        return await db.PageVersions
            .Where(x => x.PageId == request.PageId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new PageVersionDto(x.Id, x.Version, x.CreatedAt, x.Reason, x.Snapshot))
            .ToListAsync(cancellationToken);
    }
}
