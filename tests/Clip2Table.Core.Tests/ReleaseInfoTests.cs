using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Clip2Table.Core.Updates;

namespace Clip2Table.Core.Tests;

public sealed class ReleaseInfoTests
{
    private const string Repo = "owner/app";
    private const string Asset = "App.exe";
    private static readonly byte[] Payload = [1, 2, 3, 4, 5];
    private static readonly string PayloadDigest = "sha256:" + Convert.ToHexStringLower(SHA256.HashData(Payload));

    private static JsonObject Release(string tag = "v1.2.0", JsonObject? asset = null) => new()
    {
        ["tag_name"] = tag,
        ["draft"] = false,
        ["prerelease"] = false,
        ["html_url"] = $"https://github.com/{Repo}/releases/tag/{tag}",
        ["assets"] = new JsonArray(
            new JsonObject { ["name"] = "App-1.2.0.zip", ["size"] = 9, ["digest"] = PayloadDigest, ["browser_download_url"] = $"https://github.com/{Repo}/releases/download/{tag}/App-1.2.0.zip" },
            asset ?? ExeAsset(tag)),
    };

    private static JsonObject ExeAsset(string tag = "v1.2.0") => new()
    {
        ["name"] = Asset,
        ["size"] = Payload.Length,
        ["digest"] = PayloadDigest,
        ["browser_download_url"] = $"https://github.com/{Repo}/releases/download/{tag}/{Asset}",
    };

    private static ReleaseInfo? Parse(JsonNode json) => ReleaseInfo.Parse(json.ToJsonString(), Repo, Asset);

    [Fact]
    public void Parses_release_and_exe_asset()
    {
        var info = Parse(Release())!;

        Assert.Equal(new ReleaseVersion(1, 2, 0), info.Version);
        Assert.Equal($"https://github.com/{Repo}/releases/tag/v1.2.0", info.PageUrl.AbsoluteUri);
        var exe = Assert.IsType<ReleaseAsset>(info.Executable);
        Assert.Equal(Asset, exe.Name);
        Assert.Equal(Payload.Length, exe.Size);
        Assert.Equal($"https://github.com/{Repo}/releases/download/v1.2.0/{Asset}", exe.DownloadUrl.AbsoluteUri);
        Assert.True(exe.Matches(Payload));
    }

    [Fact]
    public void Asset_rejects_other_content_or_length()
    {
        var exe = Parse(Release())!.Executable!;
        Assert.False(exe.Matches([1, 2, 3, 4, 6]));
        Assert.False(exe.Matches([1, 2, 3, 4]));
        Assert.False(exe.Matches([]));
    }

    [Theory]
    [InlineData("draft")]
    [InlineData("prerelease")]
    public void Skips_drafts_and_prereleases(string flag)
    {
        var json = Release();
        json[flag] = true;
        Assert.Null(Parse(json));
    }

    [Theory]
    [InlineData("latest")]
    [InlineData("v1.2")]
    public void Skips_unparseable_tags(string tag) => Assert.Null(Parse(Release(tag)));

    [Theory]
    [InlineData("https://github.com/someone-else/app/releases/tag/v1.2.0")]
    [InlineData("http://github.com/owner/app/releases/tag/v1.2.0")]
    [InlineData("https://evil.example/owner/app/releases/tag/v1.2.0")]
    [InlineData("https://github.com/owner/app/releases/../../../x")]
    public void Skips_release_pages_outside_the_repository(string url)
    {
        var json = Release();
        json["html_url"] = url;
        Assert.Null(Parse(json));
    }

    [Theory]
    [InlineData("browser_download_url", "https://evil.example/owner/app/releases/download/v1.2.0/App.exe")]
    [InlineData("browser_download_url", "https://github.com/owner/other/releases/download/v1.2.0/App.exe")]
    [InlineData("browser_download_url", "http://github.com/owner/app/releases/download/v1.2.0/App.exe")]
    [InlineData("digest", "sha1:0123456789abcdef0123456789abcdef01234567")]
    [InlineData("digest", "sha256:tooshort")]
    [InlineData("digest", "sha256:zz18632ba822eb1b45a224420d6d6a9d57166921bbf3ec8807d03cbbd11a5e2")]
    public void Untrusted_or_unverifiable_exe_is_left_out(string field, string value)
    {
        var asset = ExeAsset();
        asset[field] = value;
        var info = Parse(Release(asset: asset))!;
        Assert.NotNull(info);
        Assert.Null(info.Executable);
    }

    [Theory]
    [InlineData("digest")]
    [InlineData("size")]
    [InlineData("browser_download_url")]
    public void Exe_missing_a_field_is_left_out(string field)
    {
        var asset = ExeAsset();
        asset.Remove(field);
        Assert.Null(Parse(Release(asset: asset))!.Executable);
    }

    [Fact]
    public void Release_without_the_exe_still_parses()
    {
        var asset = ExeAsset();
        asset["name"] = "Other.exe";
        var info = Parse(Release(asset: asset))!;
        Assert.Equal(new ReleaseVersion(1, 2, 0), info.Version);
        Assert.Null(info.Executable);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{"tag_name": 5, "html_url": "https://github.com/owner/app/releases/tag/v1"}""")]
    [InlineData("""{"message": "Not Found"}""")]
    public void Malformed_responses_return_null(string json) => Assert.Null(ReleaseInfo.Parse(json, Repo, Asset));
}
