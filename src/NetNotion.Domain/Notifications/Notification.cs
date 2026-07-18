using NetNotion.Domain.Common;

namespace NetNotion.Domain.Notifications;

public sealed class Notification : AuditableEntity
{
    private Notification() { }

    public Notification(Guid recipientId, string kind, string title, string body, Guid? pageId)
    {
        RecipientId = recipientId;
        Kind = string.IsNullOrWhiteSpace(kind) ? throw new DomainException("Notification kind is required.") : kind.Trim();
        Title = string.IsNullOrWhiteSpace(title) ? throw new DomainException("Notification title is required.") : title.Trim();
        Body = body.Trim();
        PageId = pageId;
    }

    public Guid RecipientId { get; private set; }
    public string Kind { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public Guid? PageId { get; private set; }
    public bool Read { get; private set; }

    public void MarkRead() => Read = true;
}
