using MediatR;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;
using NetNotion.Domain.Pages;

namespace NetNotion.Application.Pages;

public sealed record GetPageQuery(Guid PageId) : IRequest<PageDto>;

public sealed class GetPageQueryHandler(IAppDbContext db, ICurrentUser currentUser, IPermissionService permissions) : IRequestHandler<GetPageQuery, PageDto>
{
    public async Task<PageDto> Handle(GetPageQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        var page = await db.Pages.SingleOrDefaultAsync(x => x.Id == request.PageId && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Page not found.");

        var access = await permissions.GetPageAccessAsync(userId, page.Id, cancellationToken);
        if (access < PageAccess.View)
        {
            throw new ForbiddenException("You do not have access to this page.");
        }

        var blocks = await db.Blocks
            .Where(x => x.PageId == page.Id && !x.IsDeleted)
            .OrderBy(x => x.SortKey)
            .Select(x => new BlockDto(x.Id, x.ParentBlockId, x.Type, x.Content, x.SortKey, x.Version))
            .ToListAsync(cancellationToken);

        return new PageDto(page.Id, page.WorkspaceId, page.ParentPageId, page.Title, page.Version, access, blocks);
    }
}
