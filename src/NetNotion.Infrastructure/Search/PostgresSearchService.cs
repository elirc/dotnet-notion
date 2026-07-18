using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Infrastructure.Persistence;

namespace NetNotion.Infrastructure.Search;

public sealed class PostgresSearchService(AppDbContext db, IPermissionService permissions) : ISearchService
{
    public async Task<IReadOnlyList<SearchResult>> SearchPagesAsync(Guid userId, Guid workspaceId, string query, int page, int pageSize, CancellationToken cancellationToken)
    {
        var matches = await db.Pages
            .FromSqlInterpolated($"""
                select distinct p.*
                from pages p
                left join blocks b on b."PageId" = p."Id" and b."IsDeleted" = false
                where p."WorkspaceId" = {workspaceId}
                  and p."IsDeleted" = false
                  and (
                    to_tsvector('english', coalesce(p."Title", '')) @@ plainto_tsquery('english', {query})
                    or to_tsvector('english', coalesce(b."Content"::text, '')) @@ plainto_tsquery('english', {query})
                  )
                order by p."Title"
                offset {(page - 1) * pageSize}
                limit {pageSize * 2}
                """)
            .ToListAsync(cancellationToken);

        var readable = new List<SearchResult>();
        foreach (var match in matches)
        {
            if (await permissions.GetPageAccessAsync(userId, match.Id, cancellationToken) > NetNotion.Domain.Pages.PageAccess.None)
            {
                readable.Add(new SearchResult(match.Id, match.Title, match.Title, 1));
            }
            if (readable.Count == pageSize)
            {
                break;
            }
        }

        return readable;
    }
}
