using FluentAssertions;
using NetNotion.Domain.Common;

namespace NetNotion.UnitTests;

public sealed class FractionalIndexTests
{
    [Fact]
    public void Between_creates_key_between_neighbors()
    {
        var key = FractionalIndex.Between("A", "C");

        key.Should().Be("B");
        string.CompareOrdinal("A", key).Should().BeNegative();
        string.CompareOrdinal(key, "C").Should().BeNegative();
    }

    [Fact]
    public void Between_handles_empty_bounds()
    {
        FractionalIndex.Between(null, null).Should().NotBeNullOrWhiteSpace();
    }
}
