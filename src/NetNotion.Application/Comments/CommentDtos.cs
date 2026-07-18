namespace NetNotion.Application.Comments;

public sealed record CommentThreadDto(Guid Id, Guid PageId, Guid? BlockId, string? SelectedText, bool IsResolved, IReadOnlyList<CommentDto> Comments);
public sealed record CommentDto(Guid Id, Guid AuthorId, string Body, DateTimeOffset CreatedAt);
