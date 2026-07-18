namespace NetNotion.Domain.Common;

public abstract class SoftDeletableEntity : AuditableEntity
{
    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public Guid? DeletedById { get; private set; }

    public void SoftDelete(Guid userId, DateTimeOffset now)
    {
        IsDeleted = true;
        DeletedAt = now;
        DeletedById = userId;
    }

    public void Restore()
    {
        IsDeleted = false;
        DeletedAt = null;
        DeletedById = null;
    }
}
