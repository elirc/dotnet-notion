using FluentValidation;
using MediatR;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;
using NetNotion.Domain.Common;
using NetNotion.Domain.Pages;

namespace NetNotion.Application.Pages;

public sealed record CreatePageCommand(Guid WorkspaceId, Guid? ParentPageId, string Title, string? PreviousSortKey, string? NextSortKey) : IRequest<IdResponse>;

public sealed class CreatePageCommandValidator : AbstractValidator<CreatePageCommand>
{
    public CreatePageCommandValidator()
    {
        RuleFor(x => x.WorkspaceId).NotEmpty();
        RuleFor(x => x.Title).MaximumLength(240);
    }
}

public sealed class CreatePageCommandHandler(IAppDbContext db, ICurrentUser currentUser, IPermissionService permissions) : IRequestHandler<CreatePageCommand, IdResponse>
{
    public async Task<IdResponse> Handle(CreatePageCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        await permissions.EnsureWorkspaceRoleAsync(userId, request.WorkspaceId, cancellationToken);

        if (request.ParentPageId.HasValue)
        {
            await permissions.EnsurePageAccessAsync(userId, request.ParentPageId.Value, PageAccess.Edit, cancellationToken);
        }

        var page = new Page(request.WorkspaceId, request.ParentPageId, request.Title, FractionalIndex.Between(request.PreviousSortKey, request.NextSortKey));
        db.Pages.Add(page);
        db.PagePermissions.Add(new PagePermission(page.Id, userId, PageAccess.FullAccess));
        await db.SaveChangesAsync(cancellationToken);
        return new IdResponse(page.Id);
    }
}
