namespace NetNotion.Application.Abstractions;

public sealed record SearchResult(Guid PageId, string Title, string Snippet, double Rank);

public interface ISearchService
{
    Task<IReadOnlyList<SearchResult>> SearchPagesAsync(Guid userId, Guid workspaceId, string query, int page, int pageSize, CancellationToken cancellationToken);
}
