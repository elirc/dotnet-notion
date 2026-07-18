using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;
using NetNotion.Domain.Pages;

namespace NetNotion.Application.Pages;

public sealed record CreatePageVersionCommand(Guid PageId, string Reason) : IRequest<Guid>;

public sealed class CreatePageVersionCommandValidator : AbstractValidator<CreatePageVersionCommand>
{
    public CreatePageVersionCommandValidator()
    {
        RuleFor(x => x.PageId).NotEmpty();
        RuleFor(x => x.Reason).MaximumLength(120);
    }
}

public sealed class CreatePageVersionCommandHandler(IAppDbContext db, ICurrentUser currentUser, IPermissionService permissions) : IRequestHandler<CreatePageVersionCommand, Guid>
{
    public async Task<Guid> Handle(CreatePageVersionCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        await permissions.EnsurePageAccessAsync(userId, request.PageId, PageAccess.Edit, cancellationToken);
        var snapshot = await PageSnapshotBuilder.BuildAsync(db, request.PageId, cancellationToken);
        var version = new PageVersion(request.PageId, snapshot.PageVersion, snapshot.Json, request.Reason, userId);
        db.PageVersions.Add(version);
        await db.SaveChangesAsync(cancellationToken);
        return version.Id;
    }
}

internal sealed record PageSnapshot(long PageVersion, JsonDocument Json);

internal static class PageSnapshotBuilder
{
    public static async Task<PageSnapshot> BuildAsync(IAppDbContext db, Guid pageId, CancellationToken cancellationToken)
    {
        var page = await db.Pages.SingleOrDefaultAsync(x => x.Id == pageId && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Page not found.");
        var blocks = await db.Blocks
            .Where(x => x.PageId == pageId && !x.IsDeleted)
            .OrderBy(x => x.SortKey)
            .Select(x => new { x.Id, x.ParentBlockId, x.Type, x.Content, x.SortKey, x.Version })
            .ToListAsync(cancellationToken);

        var json = JsonSerializer.SerializeToDocument(new
        {
            page = new { page.Id, page.Title, page.ParentPageId, page.SortKey, page.Version },
            blocks
        });

        return new PageSnapshot(page.Version, json);
    }
}
