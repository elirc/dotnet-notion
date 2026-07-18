using System.Text.Json;
using NetNotion.Domain.Blocks;
using NetNotion.Domain.Pages;

namespace NetNotion.Application.Pages;

public sealed record BlockDto(Guid Id, Guid? ParentBlockId, BlockType Type, JsonDocument Content, string SortKey, long Version);
public sealed record PageDto(Guid Id, Guid WorkspaceId, Guid? ParentPageId, string Title, long Version, PageAccess Access, IReadOnlyList<BlockDto> Blocks);
public sealed record PageVersionDto(Guid Id, long Version, DateTimeOffset CreatedAt, string Reason, JsonDocument Snapshot);
