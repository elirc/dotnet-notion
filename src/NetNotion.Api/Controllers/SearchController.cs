using MediatR;
using Microsoft.AspNetCore.Mvc;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;
using NetNotion.Application.Pages;

namespace NetNotion.Api.Controllers;

public sealed class SearchController(ISender sender) : ApiControllerBase(sender)
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<SearchResult>>> Search([FromQuery] Guid workspaceId, [FromQuery] string query, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
        => Ok(await Sender.Send(new SearchPagesQuery(workspaceId, query, page, pageSize), cancellationToken));
}
