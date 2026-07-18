using MediatR;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;
using NetNotion.Domain.Pages;

namespace NetNotion.Application.Comments;

public sealed record ResolveCommentThreadCommand(Guid ThreadId, bool Resolved) : IRequest;

public sealed class ResolveCommentThreadCommandHandler(IAppDbContext db, ICurrentUser currentUser, IPermissionService permissions) : IRequestHandler<ResolveCommentThreadCommand>
{
    public async Task Handle(ResolveCommentThreadCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        var thread = await db.CommentThreads.SingleOrDefaultAsync(x => x.Id == request.ThreadId, cancellationToken)
            ?? throw new NotFoundException("Comment thread not found.");
        await permissions.EnsurePageAccessAsync(userId, thread.PageId, PageAccess.Comment, cancellationToken);
        if (request.Resolved)
        {
            thread.Resolve();
        }
        else
        {
            thread.Reopen();
        }
        await db.SaveChangesAsync(cancellationToken);
    }
}
