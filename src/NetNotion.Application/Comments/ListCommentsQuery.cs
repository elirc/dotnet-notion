using MediatR;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;
using NetNotion.Domain.Pages;

namespace NetNotion.Application.Comments;

public sealed record ListCommentsQuery(Guid PageId) : IRequest<IReadOnlyList<CommentThreadDto>>;

public sealed class ListCommentsQueryHandler(IAppDbContext db, ICurrentUser currentUser, IPermissionService permissions) : IRequestHandler<ListCommentsQuery, IReadOnlyList<CommentThreadDto>>
{
    public async Task<IReadOnlyList<CommentThreadDto>> Handle(ListCommentsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        await permissions.EnsurePageAccessAsync(userId, request.PageId, PageAccess.View, cancellationToken);

        var threads = await db.CommentThreads
            .Where(x => x.PageId == request.PageId)
            .ToListAsync(cancellationToken);
        var threadIds = threads.Select(x => x.Id).ToList();
        var comments = await db.Comments
            .Where(x => threadIds.Contains(x.ThreadId))
            .ToListAsync(cancellationToken);

        return threads
            .Select(x => new CommentThreadDto(
                x.Id,
                x.PageId,
                x.BlockId,
                x.SelectedText,
                x.IsResolved,
                comments.Where(c => c.ThreadId == x.Id).OrderBy(c => c.CreatedAt).Select(c => new CommentDto(c.Id, c.AuthorId, c.Body, c.CreatedAt)).ToList()))
            .ToList();
    }
}
