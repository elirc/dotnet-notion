using MediatR;
using Microsoft.AspNetCore.Mvc;
using NetNotion.Application.Blocks;

namespace NetNotion.Api.Controllers;

public sealed class BlocksController(ISender sender) : ApiControllerBase(sender)
{
    [HttpPost("batch")]
    public async Task<ActionResult<BatchBlockMutationsResult>> Batch(BatchBlockMutationsCommand command, CancellationToken cancellationToken)
        => Ok(await Sender.Send(command, cancellationToken));
}
