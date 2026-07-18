using System.Reflection;
using Microsoft.EntityFrameworkCore;
using NetNotion.Application.Abstractions;
using NetNotion.Domain.Auth;
using NetNotion.Domain.Blocks;
using NetNotion.Domain.Comments;
using NetNotion.Domain.Notifications;
using NetNotion.Domain.Pages;
using NetNotion.Domain.Workspaces;

namespace NetNotion.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Workspace> Workspaces => Set<Workspace>();
    public DbSet<WorkspaceMember> WorkspaceMembers => Set<WorkspaceMember>();
    public DbSet<Page> Pages => Set<Page>();
    public DbSet<Block> Blocks => Set<Block>();
    public DbSet<PagePermission> PagePermissions => Set<PagePermission>();
    public DbSet<PublicShareLink> PublicShareLinks => Set<PublicShareLink>();
    public DbSet<PageVersion> PageVersions => Set<PageVersion>();
    public DbSet<CommentThread> CommentThreads => Set<CommentThread>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}
