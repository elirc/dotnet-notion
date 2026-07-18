using MediatR;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;
using NetNotion.Domain.Pages;

namespace NetNotion.Application.Pages;

public sealed record TrashPageCommand(Guid PageId) : IRequest;
public sealed record RestorePageCommand(Guid PageId) : IRequest;

public sealed class TrashPageCommandHandler(IAppDbContext db, ICurrentUser currentUser, IPermissionService permissions, IClock clock) : IRequestHandler<TrashPageCommand>, IRequestHandler<RestorePageCommand>
{
    public async Task Handle(TrashPageCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        await permissions.EnsurePageAccessAsync(userId, request.PageId, PageAccess.FullAccess, cancellationToken);
        var page = await db.Pages.SingleOrDefaultAsync(x => x.Id == request.PageId, cancellationToken)
            ?? throw new NotFoundException("Page not found.");
        page.SoftDelete(userId, clock.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task Handle(RestorePageCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        await permissions.EnsurePageAccessAsync(userId, request.PageId, PageAccess.FullAccess, cancellationToken);
        var page = await db.Pages.SingleOrDefaultAsync(x => x.Id == request.PageId, cancellationToken)
            ?? throw new NotFoundException("Page not found.");
        page.Restore();
        await db.SaveChangesAsync(cancellationToken);
    }
}
