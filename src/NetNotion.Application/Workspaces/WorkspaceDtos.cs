using NetNotion.Domain.Workspaces;

namespace NetNotion.Application.Workspaces;

public sealed record WorkspaceDto(Guid Id, string Name, WorkspaceRole Role);
public sealed record PageTreeItemDto(Guid Id, Guid? ParentPageId, string Title, string SortKey, bool IsFavorite, IReadOnlyList<PageTreeItemDto> Children);
