using Microsoft.EntityFrameworkCore;
using NetNotion.Domain.Auth;
using NetNotion.Domain.Blocks;
using NetNotion.Domain.Comments;
using NetNotion.Domain.Notifications;
using NetNotion.Domain.Pages;
using NetNotion.Domain.Workspaces;

namespace NetNotion.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<Workspace> Workspaces { get; }
    DbSet<WorkspaceMember> WorkspaceMembers { get; }
    DbSet<Page> Pages { get; }
    DbSet<Block> Blocks { get; }
    DbSet<PagePermission> PagePermissions { get; }
    DbSet<PublicShareLink> PublicShareLinks { get; }
    DbSet<PageVersion> PageVersions { get; }
    DbSet<CommentThread> CommentThreads { get; }
    DbSet<Comment> Comments { get; }
    DbSet<Notification> Notifications { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
