using MediatR;
using Microsoft.AspNetCore.Mvc;
using NetNotion.Application.Common;
using NetNotion.Application.Workspaces;

namespace NetNotion.Api.Controllers;

public sealed class WorkspacesController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WorkspaceDto>>> List(CancellationToken cancellationToken)
        => Ok(await Sender.Send(new ListWorkspacesQuery(), cancellationToken));

    [HttpPost]
    public async Task<ActionResult<IdResponse>> Create(CreateWorkspaceCommand command, CancellationToken cancellationToken)
        => Ok(await Sender.Send(command, cancellationToken));

    [HttpGet("{workspaceId:guid}/tree")]
    public async Task<ActionResult<IReadOnlyList<PageTreeItemDto>>> Tree(Guid workspaceId, CancellationToken cancellationToken)
        => Ok(await Sender.Send(new GetPageTreeQuery(workspaceId), cancellationToken));
}
