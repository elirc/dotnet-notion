using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;
using NetNotion.Domain.Pages;

namespace NetNotion.Application.Pages;

public sealed record RenamePageCommand(Guid PageId, string Title) : IRequest;

public sealed class RenamePageCommandValidator : AbstractValidator<RenamePageCommand>
{
    public RenamePageCommandValidator() => RuleFor(x => x.Title).MaximumLength(240);
}

public sealed class RenamePageCommandHandler(IAppDbContext db, ICurrentUser currentUser, IPermissionService permissions) : IRequestHandler<RenamePageCommand>
{
    public async Task Handle(RenamePageCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        await permissions.EnsurePageAccessAsync(userId, request.PageId, PageAccess.Edit, cancellationToken);
        var page = await db.Pages.SingleOrDefaultAsync(x => x.Id == request.PageId && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Page not found.");
        page.Rename(request.Title);
        await db.SaveChangesAsync(cancellationToken);
    }
}
