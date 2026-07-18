namespace NetNotion.Domain.Common;

public abstract class AuditableEntity : Entity
{
    public DateTimeOffset CreatedAt { get; private set; } = DateTimeOffset.UtcNow;
    public Guid? CreatedById { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }
    public Guid? UpdatedById { get; private set; }

    public void MarkCreated(Guid? userId, DateTimeOffset now)
    {
        CreatedById = userId;
        CreatedAt = now;
    }

    public void MarkUpdated(Guid? userId, DateTimeOffset now)
    {
        UpdatedById = userId;
        UpdatedAt = now;
    }
}
