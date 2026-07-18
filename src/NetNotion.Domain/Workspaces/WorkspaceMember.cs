using NetNotion.Domain.Common;

namespace NetNotion.Domain.Workspaces;

public sealed class WorkspaceMember : AuditableEntity
{
    private WorkspaceMember() { }

    public WorkspaceMember(Guid workspaceId, Guid userId, WorkspaceRole role)
    {
        WorkspaceId = workspaceId;
        UserId = userId;
        Role = role;
    }

    public Guid WorkspaceId { get; private set; }
    public Guid UserId { get; private set; }
    public WorkspaceRole Role { get; private set; }

    public void ChangeRole(WorkspaceRole role)
    {
        Role = role;
    }
}
