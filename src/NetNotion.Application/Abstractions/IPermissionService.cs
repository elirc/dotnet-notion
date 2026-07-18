using NetNotion.Domain.Pages;

namespace NetNotion.Application.Abstractions;

public interface IPermissionService
{
    Task<PageAccess> GetPageAccessAsync(Guid userId, Guid pageId, CancellationToken cancellationToken);
    Task EnsurePageAccessAsync(Guid userId, Guid pageId, PageAccess requiredAccess, CancellationToken cancellationToken);
    Task EnsureWorkspaceRoleAsync(Guid userId, Guid workspaceId, CancellationToken cancellationToken);
    Task InvalidatePageAccessAsync(Guid pageId, CancellationToken cancellationToken);
}
