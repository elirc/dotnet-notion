using NetNotion.Domain.Common;

namespace NetNotion.Domain.Workspaces;

public sealed class Workspace : SoftDeletableEntity
{
    private readonly List<WorkspaceMember> _members = [];

    private Workspace() { }

    public Workspace(string name, Guid ownerId)
    {
        Rename(name);
        _members.Add(new WorkspaceMember(Id, ownerId, WorkspaceRole.Owner));
    }

    public string Name { get; private set; } = string.Empty;
    public IReadOnlyCollection<WorkspaceMember> Members => _members;

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Workspace name is required.");
        }

        Name = name.Trim();
    }
}
