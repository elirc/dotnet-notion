using System.Text.Json;
using NetNotion.Domain.Common;

namespace NetNotion.Domain.Blocks;

public sealed class Block : SoftDeletableEntity
{
    private Block() { }

    public Block(Guid pageId, Guid? parentBlockId, BlockType type, JsonDocument content, string sortKey)
    {
        PageId = pageId;
        ParentBlockId = parentBlockId;
        Type = type;
        Content = content;
        SortKey = string.IsNullOrWhiteSpace(sortKey) ? throw new DomainException("Sort key is required.") : sortKey;
    }

    public Guid PageId { get; private set; }
    public Guid? ParentBlockId { get; private set; }
    public BlockType Type { get; private set; }
    public JsonDocument Content { get; private set; } = JsonDocument.Parse("{}");
    public string SortKey { get; private set; } = string.Empty;
    public long Version { get; private set; } = 1;

    public void Update(BlockType type, JsonDocument content, long expectedVersion)
    {
        Type = type;
        Content = content;
        Version++;
    }

    public void Move(Guid? parentBlockId, string sortKey)
    {
        ParentBlockId = parentBlockId;
        SortKey = string.IsNullOrWhiteSpace(sortKey) ? throw new DomainException("Sort key is required.") : sortKey;
        Version++;
    }
}
