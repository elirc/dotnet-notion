using NetNotion.Domain.Common;

namespace NetNotion.Domain.Pages;

public sealed class Page : SoftDeletableEntity
{
    private Page() { }

    public Page(Guid workspaceId, Guid? parentPageId, string title, string sortKey)
    {
        WorkspaceId = workspaceId;
        ParentPageId = parentPageId;
        Rename(title);
        SortKey = string.IsNullOrWhiteSpace(sortKey) ? throw new DomainException("Sort key is required.") : sortKey;
    }

    public Guid WorkspaceId { get; private set; }
    public Guid? ParentPageId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string SortKey { get; private set; } = string.Empty;
    public bool IsFavorite { get; private set; }
    public long Version { get; private set; } = 1;

    public void Rename(string title)
    {
        Title = string.IsNullOrWhiteSpace(title) ? "Untitled" : title.Trim();
        TouchVersion();
    }

    public void Move(Guid? parentPageId, string sortKey)
    {
        ParentPageId = parentPageId;
        SortKey = string.IsNullOrWhiteSpace(sortKey) ? throw new DomainException("Sort key is required.") : sortKey;
        TouchVersion();
    }

    public void ToggleFavorite(bool isFavorite)
    {
        IsFavorite = isFavorite;
    }

    public void TouchVersion()
    {
        Version++;
    }
}
