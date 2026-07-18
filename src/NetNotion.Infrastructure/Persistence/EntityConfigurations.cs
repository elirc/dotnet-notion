using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NetNotion.Domain.Auth;
using NetNotion.Domain.Blocks;
using NetNotion.Domain.Comments;
using NetNotion.Domain.Notifications;
using NetNotion.Domain.Pages;
using NetNotion.Domain.Workspaces;

namespace NetNotion.Infrastructure.Persistence;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Email).HasMaxLength(320).IsRequired();
        builder.Property(x => x.DisplayName).HasMaxLength(120).IsRequired();
        builder.HasIndex(x => x.Email).IsUnique();
    }
}

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("refresh_tokens");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
        builder.HasIndex(x => x.TokenHash).IsUnique();
    }
}

public sealed class WorkspaceConfiguration : IEntityTypeConfiguration<Workspace>
{
    public void Configure(EntityTypeBuilder<Workspace> builder)
    {
        builder.ToTable("workspaces");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.HasMany(typeof(WorkspaceMember), "_members").WithOne().HasForeignKey(nameof(WorkspaceMember.WorkspaceId));
        builder.Navigation("_members").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class WorkspaceMemberConfiguration : IEntityTypeConfiguration<WorkspaceMember>
{
    public void Configure(EntityTypeBuilder<WorkspaceMember> builder)
    {
        builder.ToTable("workspace_members");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(32);
        builder.HasIndex(x => new { x.WorkspaceId, x.UserId }).IsUnique();
    }
}

public sealed class PageConfiguration : IEntityTypeConfiguration<Page>
{
    public void Configure(EntityTypeBuilder<Page> builder)
    {
        builder.ToTable("pages");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(240).IsRequired();
        builder.Property(x => x.SortKey).HasMaxLength(128).IsRequired();
        builder.Property<uint>("xmin").IsRowVersion();
        builder.HasIndex(x => new { x.WorkspaceId, x.ParentPageId, x.SortKey });
        builder.HasIndex(x => x.IsDeleted);
    }
}

public sealed class BlockConfiguration : IEntityTypeConfiguration<Block>
{
    public void Configure(EntityTypeBuilder<Block> builder)
    {
        builder.ToTable("blocks");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.Content).HasColumnType("jsonb");
        builder.Property(x => x.SortKey).HasMaxLength(128).IsRequired();
        builder.Property<uint>("xmin").IsRowVersion();
        builder.HasIndex(x => new { x.PageId, x.ParentBlockId, x.SortKey });
    }
}

public sealed class PagePermissionConfiguration : IEntityTypeConfiguration<PagePermission>
{
    public void Configure(EntityTypeBuilder<PagePermission> builder)
    {
        builder.ToTable("page_permissions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Access).HasConversion<string>().HasMaxLength(32);
        builder.HasIndex(x => new { x.PageId, x.UserId }).IsUnique();
    }
}

public sealed class PublicShareLinkConfiguration : IEntityTypeConfiguration<PublicShareLink>
{
    public void Configure(EntityTypeBuilder<PublicShareLink> builder)
    {
        builder.ToTable("public_share_links");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
        builder.HasIndex(x => x.TokenHash).IsUnique();
    }
}

public sealed class PageVersionConfiguration : IEntityTypeConfiguration<PageVersion>
{
    public void Configure(EntityTypeBuilder<PageVersion> builder)
    {
        builder.ToTable("page_versions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Snapshot).HasColumnType("jsonb");
        builder.Property(x => x.Reason).HasMaxLength(120);
        builder.HasIndex(x => new { x.PageId, x.Version });
    }
}

public sealed class CommentThreadConfiguration : IEntityTypeConfiguration<CommentThread>
{
    public void Configure(EntityTypeBuilder<CommentThread> builder)
    {
        builder.ToTable("comment_threads");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.SelectedText).HasMaxLength(512);
        builder.HasMany(typeof(Comment), "_comments").WithOne().HasForeignKey(nameof(Comment.ThreadId));
        builder.Navigation("_comments").UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(x => new { x.PageId, x.BlockId });
    }
}

public sealed class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        builder.ToTable("comments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Body).HasMaxLength(4000).IsRequired();
    }
}

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Kind).HasMaxLength(80);
        builder.Property(x => x.Title).HasMaxLength(200);
        builder.Property(x => x.Body).HasMaxLength(1000);
        builder.HasIndex(x => new { x.RecipientId, x.Read, x.CreatedAt });
    }
}
