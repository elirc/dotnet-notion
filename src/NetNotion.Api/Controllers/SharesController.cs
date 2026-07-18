using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetNotion.Application.Pages;

namespace NetNotion.Api.Controllers;

[ApiController]
[AllowAnonymous]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/shares")]
public sealed class SharesController(ISender sender) : ControllerBase
{
    [HttpGet("{token}")]
    public async Task<ActionResult<PageDto>> Get(string token, CancellationToken cancellationToken)
        => Ok(await sender.Send(new GetPublicSharedPageQuery(token), cancellationToken));
}
