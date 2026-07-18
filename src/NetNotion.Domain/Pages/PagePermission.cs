using NetNotion.Domain.Common;

namespace NetNotion.Domain.Pages;

public sealed class PagePermission : AuditableEntity
{
    private PagePermission() { }

    public PagePermission(Guid pageId, Guid userId, PageAccess access)
    {
        PageId = pageId;
        UserId = userId;
        Access = access;
    }

    public Guid PageId { get; private set; }
    public Guid UserId { get; private set; }
    public PageAccess Access { get; private set; }

    public void ChangeAccess(PageAccess access)
    {
        Access = access;
    }
}
