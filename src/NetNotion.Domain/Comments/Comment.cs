using NetNotion.Domain.Common;

namespace NetNotion.Domain.Comments;

public sealed class Comment : AuditableEntity
{
    private Comment() { }

    public Comment(Guid threadId, Guid authorId, string body)
    {
        ThreadId = threadId;
        AuthorId = authorId;
        Body = string.IsNullOrWhiteSpace(body) ? throw new DomainException("Comment body is required.") : body.Trim();
    }

    public Guid ThreadId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Body { get; private set; } = string.Empty;
}
