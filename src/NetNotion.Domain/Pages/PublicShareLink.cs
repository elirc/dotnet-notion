using NetNotion.Domain.Common;

namespace NetNotion.Domain.Pages;

public sealed class PublicShareLink : AuditableEntity
{
    private PublicShareLink() { }

    public PublicShareLink(Guid pageId, string tokenHash)
    {
        PageId = pageId;
        TokenHash = string.IsNullOrWhiteSpace(tokenHash) ? throw new DomainException("Token hash is required.") : tokenHash;
    }

    public Guid PageId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public bool IsEnabled { get; private set; } = true;

    public void Disable() => IsEnabled = false;
}
