using MediatR;
using Microsoft.AspNetCore.Mvc;
using NetNotion.Application.Common;
using NetNotion.Application.Pages;

namespace NetNotion.Api.Controllers;

public sealed class PagesController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet("{pageId:guid}")]
    public async Task<ActionResult<PageDto>> Get(Guid pageId, CancellationToken cancellationToken)
        => Ok(await Sender.Send(new GetPageQuery(pageId), cancellationToken));

    [HttpPost]
    public async Task<ActionResult<IdResponse>> Create(CreatePageCommand command, CancellationToken cancellationToken)
        => Ok(await Sender.Send(command, cancellationToken));

    [HttpPatch("{pageId:guid}/title")]
    public async Task<IActionResult> Rename(Guid pageId, RenamePageCommand command, CancellationToken cancellationToken)
    {
        await Sender.Send(command with { PageId = pageId }, cancellationToken);
        return NoContent();
    }

    [HttpPost("{pageId:guid}/trash")]
    public async Task<IActionResult> Trash(Guid pageId, CancellationToken cancellationToken)
    {
        await Sender.Send(new TrashPageCommand(pageId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{pageId:guid}/restore")]
    public async Task<IActionResult> Restore(Guid pageId, CancellationToken cancellationToken)
    {
        await Sender.Send(new RestorePageCommand(pageId), cancellationToken);
        return NoContent();
    }

    [HttpPost("{pageId:guid}/versions")]
    public async Task<ActionResult<Guid>> CreateVersion(Guid pageId, CreatePageVersionCommand command, CancellationToken cancellationToken)
        => Ok(await Sender.Send(command with { PageId = pageId }, cancellationToken));

    [HttpGet("{pageId:guid}/versions")]
    public async Task<ActionResult<IReadOnlyList<PageVersionDto>>> Versions(Guid pageId, CancellationToken cancellationToken)
        => Ok(await Sender.Send(new ListPageVersionsQuery(pageId), cancellationToken));

    [HttpPost("{pageId:guid}/versions/{versionId:guid}/restore")]
    public async Task<IActionResult> RestoreVersion(Guid pageId, Guid versionId, CancellationToken cancellationToken)
    {
        await Sender.Send(new RestorePageVersionCommand(pageId, versionId), cancellationToken);
        return NoContent();
    }

    [HttpPut("{pageId:guid}/permissions/{userId:guid}")]
    public async Task<IActionResult> Share(Guid pageId, Guid userId, UpsertPagePermissionCommand command, CancellationToken cancellationToken)
    {
        await Sender.Send(command with { PageId = pageId, UserId = userId }, cancellationToken);
        return NoContent();
    }

    [HttpPost("{pageId:guid}/share-links")]
    public async Task<ActionResult<object>> CreateShareLink(Guid pageId, CancellationToken cancellationToken)
    {
        var token = await Sender.Send(new CreatePublicShareLinkCommand(pageId), cancellationToken);
        return Ok(new { token });
    }
}
