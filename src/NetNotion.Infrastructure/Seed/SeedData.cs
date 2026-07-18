using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NetNotion.Domain.Auth;
using NetNotion.Domain.Blocks;
using NetNotion.Domain.Pages;
using NetNotion.Domain.Workspaces;
using NetNotion.Infrastructure.Persistence;

namespace NetNotion.Infrastructure.Seed;

public static class SeedData
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        if (await db.Users.AnyAsync())
        {
            return;
        }

        var user = new User("demo@netnotion.local", "Demo User", BCrypt.Net.BCrypt.HashPassword("Password123!"));
        db.Users.Add(user);
        var workspace = new Workspace("Product Wiki", user.Id);
        db.Workspaces.Add(workspace);
        var page = new Page(workspace.Id, null, "Welcome to NetNotion", "U");
        db.Pages.Add(page);
        db.PagePermissions.Add(new PagePermission(page.Id, user.Id, PageAccess.FullAccess));
        db.Blocks.Add(new Block(page.Id, null, BlockType.Heading, JsonDocument.Parse("""{"text":"NetNotion"}"""), "U"));
        db.Blocks.Add(new Block(page.Id, null, BlockType.Paragraph, JsonDocument.Parse("""{"text":"A collaborative docs/wiki workspace with nested blocks, comments, search, and history."}"""), "k"));
        await db.SaveChangesAsync();
    }
}
