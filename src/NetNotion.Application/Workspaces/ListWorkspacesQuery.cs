using MediatR;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Application.Common;

namespace NetNotion.Application.Workspaces;

public sealed record ListWorkspacesQuery : IRequest<IReadOnlyList<WorkspaceDto>>;

public sealed class ListWorkspacesQueryHandler(IAppDbContext db, ICurrentUser currentUser) : IRequestHandler<ListWorkspacesQuery, IReadOnlyList<WorkspaceDto>>
{
    public async Task<IReadOnlyList<WorkspaceDto>> Handle(ListWorkspacesQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Authentication is required.");
        return await db.WorkspaceMembers
            .Where(x => x.UserId == userId)
            .Join(db.Workspaces, member => member.WorkspaceId, workspace => workspace.Id, (member, workspace) => new WorkspaceDto(workspace.Id, workspace.Name, member.Role))
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }
}
