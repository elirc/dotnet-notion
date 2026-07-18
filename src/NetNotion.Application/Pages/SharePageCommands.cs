using System.Security.Cryptography;
using System.Text;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;
using NetNotion.Domain.Pages;

namespace NetNotion.Application.Pages;

public sealed record UpsertPagePermissionCommand(Guid PageId, Guid UserId, PageAccess Access) : IRequest;
public sealed record CreatePublicShareLinkCommand(Guid PageId) : IRequest<string>;
public sealed record GetPublicSharedPageQuery(string Token) : IRequest<PageDto>;

public sealed class UpsertPagePermissionCommandValidator : AbstractValidator<UpsertPagePermissionCommand>
{
    public UpsertPagePermissionCommandValidator()
    {
        RuleFor(x => x.PageId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Access).IsInEnum();
    }
}

public sealed class UpsertPagePermissionCommandHandler(IAppDbContext db, ICurrentUser currentUser, IPermissionService permissions)
    : IRequestHandler<UpsertPagePermissionCommand>
{
    public async Task Handle(UpsertPagePermissionCommand request, CancellationToken cancellationToken)
    {
        var actorId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        await permissions.EnsurePageAccessAsync(actorId, request.PageId, PageAccess.FullAccess, cancellationToken);
        var permission = await db.PagePermissions.SingleOrDefaultAsync(x => x.PageId == request.PageId && x.UserId == request.UserId, cancellationToken);
        if (permission is null)
        {
            db.PagePermissions.Add(new PagePermission(request.PageId, request.UserId, request.Access));
        }
        else
        {
            permission.ChangeAccess(request.Access);
        }
        await db.SaveChangesAsync(cancellationToken);
        await permissions.InvalidatePageAccessAsync(request.PageId, cancellationToken);
    }
}

public sealed class CreatePublicShareLinkCommandHandler(IAppDbContext db, ICurrentUser currentUser, IPermissionService permissions)
    : IRequestHandler<CreatePublicShareLinkCommand, string>
{
    public async Task<string> Handle(CreatePublicShareLinkCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        await permissions.EnsurePageAccessAsync(userId, request.PageId, PageAccess.FullAccess, cancellationToken);
        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        db.PublicShareLinks.Add(new PublicShareLink(request.PageId, Hash(token)));
        await db.SaveChangesAsync(cancellationToken);
        return token;
    }

    internal static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}

public sealed class GetPublicSharedPageQueryHandler(IAppDbContext db) : IRequestHandler<GetPublicSharedPageQuery, PageDto>
{
    public async Task<PageDto> Handle(GetPublicSharedPageQuery request, CancellationToken cancellationToken)
    {
        var tokenHash = CreatePublicShareLinkCommandHandler.Hash(request.Token);
        var link = await db.PublicShareLinks.SingleOrDefaultAsync(x => x.TokenHash == tokenHash && x.IsEnabled, cancellationToken)
            ?? throw new NotFoundException("Share link not found.");
        var page = await db.Pages.SingleOrDefaultAsync(x => x.Id == link.PageId && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Page not found.");
        var blocks = await db.Blocks
            .Where(x => x.PageId == page.Id && !x.IsDeleted)
            .OrderBy(x => x.SortKey)
            .Select(x => new BlockDto(x.Id, x.ParentBlockId, x.Type, x.Content, x.SortKey, x.Version))
            .ToListAsync(cancellationToken);

        return new PageDto(page.Id, page.WorkspaceId, page.ParentPageId, page.Title, page.Version, PageAccess.View, blocks);
    }
}
