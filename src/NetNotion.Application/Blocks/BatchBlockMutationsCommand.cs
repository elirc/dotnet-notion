using System.Text.Json;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;
using NetNotion.Domain.Blocks;
using NetNotion.Domain.Pages;

namespace NetNotion.Application.Blocks;

public sealed record BatchBlockMutationsCommand(Guid PageId, long ClientPageVersion, IReadOnlyList<BlockMutationDto> Mutations, string IdempotencyKey) : IRequest<BatchBlockMutationsResult>;
public sealed record BlockMutationDto(string Operation, Guid? BlockId, Guid? ParentBlockId, BlockType? Type, JsonDocument? Content, string? SortKey, long? ExpectedVersion);
public sealed record BatchBlockMutationsResult(long PageVersion, bool HadConflicts, IReadOnlyList<Guid> ChangedBlockIds);

public sealed class BatchBlockMutationsCommandValidator : AbstractValidator<BatchBlockMutationsCommand>
{
    public BatchBlockMutationsCommandValidator()
    {
        RuleFor(x => x.PageId).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Mutations).NotEmpty().Must(x => x.Count <= 100).WithMessage("At most 100 block mutations may be applied at once.");
    }
}

public sealed class BatchBlockMutationsCommandHandler(IAppDbContext db, ICurrentUser currentUser, IPermissionService permissions)
    : IRequestHandler<BatchBlockMutationsCommand, BatchBlockMutationsResult>
{
    public async Task<BatchBlockMutationsResult> Handle(BatchBlockMutationsCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        await permissions.EnsurePageAccessAsync(userId, request.PageId, PageAccess.Edit, cancellationToken);

        var page = await db.Pages.SingleOrDefaultAsync(x => x.Id == request.PageId && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Page not found.");

        var changed = new List<Guid>();
        var hadConflicts = request.ClientPageVersion < page.Version;

        foreach (var mutation in request.Mutations)
        {
            switch (mutation.Operation.ToLowerInvariant())
            {
                case "create":
                    var created = new Block(page.Id, mutation.ParentBlockId, mutation.Type ?? BlockType.Paragraph, mutation.Content ?? JsonDocument.Parse("""{"text":""}"""), mutation.SortKey ?? "U");
                    db.Blocks.Add(created);
                    changed.Add(created.Id);
                    break;
                case "update":
                    var block = await LoadBlock(request.PageId, mutation.BlockId, cancellationToken);
                    if ((mutation.ExpectedVersion ?? block.Version) < block.Version)
                    {
                        hadConflicts = true;
                    }
                    block.Update(mutation.Type ?? block.Type, mutation.Content ?? block.Content, mutation.ExpectedVersion ?? block.Version);
                    changed.Add(block.Id);
                    break;
                case "move":
                    var moved = await LoadBlock(request.PageId, mutation.BlockId, cancellationToken);
                    moved.Move(mutation.ParentBlockId, mutation.SortKey ?? moved.SortKey);
                    changed.Add(moved.Id);
                    break;
                case "delete":
                    var deleted = await LoadBlock(request.PageId, mutation.BlockId, cancellationToken);
                    deleted.SoftDelete(userId, DateTimeOffset.UtcNow);
                    changed.Add(deleted.Id);
                    break;
                default:
                    throw new InvalidOperationException($"Unsupported block operation '{mutation.Operation}'.");
            }
        }

        page.TouchVersion();
        await db.SaveChangesAsync(cancellationToken);
        return new BatchBlockMutationsResult(page.Version, hadConflicts, changed);
    }

    private async Task<Block> LoadBlock(Guid pageId, Guid? blockId, CancellationToken cancellationToken)
    {
        if (blockId is null)
        {
            throw new InvalidOperationException("Block id is required.");
        }

        return await db.Blocks.SingleOrDefaultAsync(x => x.Id == blockId.Value && x.PageId == pageId && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Block not found.");
    }
}
