using MediatR;
using Microsoft.AspNetCore.Mvc;
using NetNotion.Application.Comments;

namespace NetNotion.Api.Controllers;

public sealed class CommentsController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet("page/{pageId:guid}")]
    public async Task<ActionResult<IReadOnlyList<CommentThreadDto>>> List(Guid pageId, CancellationToken cancellationToken)
        => Ok(await Sender.Send(new ListCommentsQuery(pageId), cancellationToken));

    [HttpPost("threads")]
    public async Task<ActionResult<Guid>> CreateThread(CreateCommentThreadCommand command, CancellationToken cancellationToken)
        => Ok(await Sender.Send(command, cancellationToken));

    [HttpPatch("threads/{threadId:guid}/resolution")]
    public async Task<IActionResult> Resolve(Guid threadId, ResolveCommentThreadCommand command, CancellationToken cancellationToken)
    {
        await Sender.Send(command with { ThreadId = threadId }, cancellationToken);
        return NoContent();
    }
}
