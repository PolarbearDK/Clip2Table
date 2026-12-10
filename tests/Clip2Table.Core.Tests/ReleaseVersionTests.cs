using Clip2Table.Core.Updates;

namespace Clip2Table.Core.Tests;

public sealed class ReleaseVersionTests
{
    [Theory]
    [InlineData("1.2.3", 1, 2, 3, null)]
    [InlineData("v1.2.3", 1, 2, 3, null)]
    [InlineData(" V10.0.7 ", 10, 0, 7, null)]
    [InlineData("1.2.3-beta.4", 1, 2, 3, "beta.4")]
    [InlineData("1.2.3+sha.abc", 1, 2, 3, null)]
    [InlineData("1.2.3-rc.1+build.5", 1, 2, 3, "rc.1")]
    public void Parses_valid_versions(string text, int major, int minor, int patch, string? prerelease) =>
        Assert.Equal(new ReleaseVersion(major, minor, patch, prerelease), ReleaseVersion.TryParse(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1.2")]
    [InlineData("1.2.3.4")]
    [InlineData("1.x.3")]
    [InlineData("1.2.3-")]
    [InlineData("1.2.3-a..b")]
    [InlineData("-1.2.3")]
    [InlineData("latest")]
    public void Rejects_invalid_versions(string? text) => Assert.Null(ReleaseVersion.TryParse(text));

    [Theory]
    [InlineData("1.0.1", "1.0.0")]
    [InlineData("1.1.0", "1.0.9")]
    [InlineData("2.0.0", "1.99.99")]
    [InlineData("1.0.10", "1.0.9")]
    [InlineData("1.0.0", "1.0.0-rc.1")]
    [InlineData("1.0.0-rc.2", "1.0.0-rc.1")]
    [InlineData("1.0.0-rc.10", "1.0.0-rc.9")]
    [InlineData("1.0.0-beta", "1.0.0-alpha")]
    [InlineData("1.0.0-alpha.beta", "1.0.0-alpha.1")]
    [InlineData("1.0.0-alpha.1", "1.0.0-alpha")]
    public void Orders_by_semver_precedence(string newer, string older)
    {
        var a = ReleaseVersion.TryParse(newer)!;
        var b = ReleaseVersion.TryParse(older)!;
        Assert.True(a.IsNewerThan(b));
        Assert.False(b.IsNewerThan(a));
    }

    [Fact]
    public void Equal_versions_are_not_newer()
    {
        var a = ReleaseVersion.TryParse("v1.2.3")!;
        var b = ReleaseVersion.TryParse("1.2.3+other")!;
        Assert.Equal(0, a.CompareTo(b));
        Assert.False(a.IsNewerThan(b));
    }

    [Theory]
    [InlineData("v1.2.3", "1.2.3")]
    [InlineData("1.2.3-beta.1+x", "1.2.3-beta.1")]
    public void Formats_without_prefix_or_metadata(string text, string expected) =>
        Assert.Equal(expected, ReleaseVersion.TryParse(text)!.ToString());
}
