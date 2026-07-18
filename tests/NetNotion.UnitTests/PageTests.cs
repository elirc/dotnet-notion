using FluentAssertions;
using NetNotion.Domain.Pages;

namespace NetNotion.UnitTests;

public sealed class PageTests
{
    [Fact]
    public void Rename_defaults_blank_title_to_untitled_and_bumps_version()
    {
        var page = new Page(Guid.NewGuid(), null, "Roadmap", "U");
        var version = page.Version;

        page.Rename("  ");

        page.Title.Should().Be("Untitled");
        page.Version.Should().BeGreaterThan(version);
    }
}
