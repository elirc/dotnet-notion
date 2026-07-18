using FluentValidation;
using MediatR;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;

namespace NetNotion.Application.Pages;

public sealed record SearchPagesQuery(Guid WorkspaceId, string Query, int Page = 1, int PageSize = 20) : IRequest<PagedResult<SearchResult>>;

public sealed class SearchPagesQueryValidator : AbstractValidator<SearchPagesQuery>
{
    public SearchPagesQueryValidator()
    {
        RuleFor(x => x.Query).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Page).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 50);
    }
}

public sealed class SearchPagesQueryHandler(ISearchService search, ICurrentUser currentUser) : IRequestHandler<SearchPagesQuery, PagedResult<SearchResult>>
{
    public async Task<PagedResult<SearchResult>> Handle(SearchPagesQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        var results = await search.SearchPagesAsync(userId, request.WorkspaceId, request.Query, request.Page, request.PageSize, cancellationToken);
        return new PagedResult<SearchResult>(results, request.Page, request.PageSize, results.Count);
    }
}
