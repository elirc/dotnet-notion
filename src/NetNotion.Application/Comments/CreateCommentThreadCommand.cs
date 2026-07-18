using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;
using NetNotion.Domain.Comments;
using NetNotion.Domain.Notifications;
using NetNotion.Domain.Pages;

namespace NetNotion.Application.Comments;

public sealed record CreateCommentThreadCommand(Guid PageId, Guid? BlockId, string? SelectedText, string Body) : IRequest<Guid>;

public sealed class CreateCommentThreadCommandValidator : AbstractValidator<CreateCommentThreadCommand>
{
    public CreateCommentThreadCommandValidator()
    {
        RuleFor(x => x.PageId).NotEmpty();
        RuleFor(x => x.Body).NotEmpty().MaximumLength(4000);
    }
}

public sealed class CreateCommentThreadCommandHandler(IAppDbContext db, ICurrentUser currentUser, IPermissionService permissions) : IRequestHandler<CreateCommentThreadCommand, Guid>
{
    public async Task<Guid> Handle(CreateCommentThreadCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        await permissions.EnsurePageAccessAsync(userId, request.PageId, PageAccess.Comment, cancellationToken);

        if (request.BlockId.HasValue && !await db.Blocks.AnyAsync(x => x.Id == request.BlockId && x.PageId == request.PageId, cancellationToken))
        {
            throw new NotFoundException("Block not found.");
        }

        var thread = new CommentThread(request.PageId, request.BlockId, request.SelectedText);
        db.CommentThreads.Add(thread);
        db.Comments.Add(new Comment(thread.Id, userId, request.Body));
        foreach (var email in MentionParser.FindEmails(request.Body))
        {
            var recipient = await db.Users.SingleOrDefaultAsync(x => x.Email == email, cancellationToken);
            if (recipient is not null && recipient.Id != userId)
            {
                db.Notifications.Add(new Notification(recipient.Id, "mention", "You were mentioned", request.Body, request.PageId));
            }
        }
        await db.SaveChangesAsync(cancellationToken);
        return thread.Id;
    }
}

internal static class MentionParser
{
    public static IEnumerable<string> FindEmails(string body)
        => body.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(x => x.StartsWith('@') && x.Contains('@', StringComparison.Ordinal))
            .Select(x => x.TrimStart('@').TrimEnd('.', ',', ';', ':', '!', '?').ToLowerInvariant())
            .Where(x => x.Contains('@'));
}
