using NetNotion.Domain.Common;

namespace NetNotion.Domain.Comments;

public sealed class CommentThread : AuditableEntity
{
    private readonly List<Comment> _comments = [];

    private CommentThread() { }

    public CommentThread(Guid pageId, Guid? blockId, string? selectedText)
    {
        PageId = pageId;
        BlockId = blockId;
        SelectedText = selectedText?.Trim();
    }

    public Guid PageId { get; private set; }
    public Guid? BlockId { get; private set; }
    public string? SelectedText { get; private set; }
    public bool IsResolved { get; private set; }
    public IReadOnlyCollection<Comment> Comments => _comments;

    public void Resolve() => IsResolved = true;
    public void Reopen() => IsResolved = false;
}
