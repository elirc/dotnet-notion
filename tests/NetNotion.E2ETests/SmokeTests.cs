using Microsoft.Playwright;

namespace NetNotion.E2ETests;

public sealed class SmokeTests
{
    [Fact(Skip = "Run after starting API and client locally.")]
    public async Task Login_page_renders()
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        var page = await browser.NewPageAsync();
        await page.GotoAsync("http://localhost:5173/login");
        await page.GetByRole(AriaRole.Heading, new PageGetByRoleOptions { Name = "NetNotion" }).IsVisibleAsync();
    }
}
