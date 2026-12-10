using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Clip2Table.Core.Updates;

/// <summary>A downloadable release file with the size and SHA-256 GitHub reports for it.</summary>
public sealed record ReleaseAsset(string Name, Uri DownloadUrl, long Size, byte[] Sha256)
{
    /// <summary>True when <paramref name="data"/> is exactly the file GitHub described.</summary>
    public bool Matches(ReadOnlySpan<byte> data) =>
        data.Length == Size && SHA256.HashData(data).AsSpan().SequenceEqual(Sha256);
}

/// <summary>A published GitHub release, read from the <c>releases/latest</c> API response.</summary>
/// <param name="Executable">The app's exe, or null when the release has no usable one (missing, or no digest).</param>
public sealed record ReleaseInfo(ReleaseVersion Version, Uri PageUrl, ReleaseAsset? Executable)
{
    /// <summary>
    /// Reads a release from GitHub's JSON. Returns null for drafts, pre-releases, unparseable tags and
    /// URLs that don't point into <paramref name="repository"/>'s releases on github.com.
    /// </summary>
    /// <param name="repository">Owner and name, such as <c>owner/repo</c>.</param>
    public static ReleaseInfo? Parse(string json, string repository, string assetName)
    {
        JsonObject root;
        try
        {
            if (JsonNode.Parse(json) is not JsonObject parsed)
            {
                return null;
            }

            root = parsed;
            if (GetBool(root, "draft") || GetBool(root, "prerelease"))
            {
                return null;
            }

            var version = ReleaseVersion.TryParse(GetString(root, "tag_name"));
            var releasesPrefix = $"https://github.com/{repository}/releases/";
            var page = TrustedUri(GetString(root, "html_url"), releasesPrefix);
            if (version is null || page is null)
            {
                return null;
            }

            ReleaseAsset? executable = null;
            if (root["assets"] is JsonArray assets)
            {
                var node = assets.OfType<JsonObject>().FirstOrDefault(a => GetString(a, "name") == assetName);
                if (node is not null)
                {
                    executable = ParseAsset(node, assetName, releasesPrefix + "download/");
                }
            }

            return new ReleaseInfo(version, page, executable);
        }
        catch (Exception ex) when (ex is JsonException or ArgumentException or InvalidOperationException)
        {
            // ArgumentException: a duplicate property name. InvalidOperationException: a value of the wrong kind.
            return null;
        }
    }

    private static ReleaseAsset? ParseAsset(JsonObject node, string name, string downloadPrefix)
    {
        var url = TrustedUri(GetString(node, "browser_download_url"), downloadPrefix);
        var size = node["size"] is JsonValue v && v.TryGetValue<long>(out var s) ? s : -1;
        var hash = ParseSha256(GetString(node, "digest"));
        return url is null || size <= 0 || hash is null ? null : new ReleaseAsset(name, url, size, hash);
    }

    private static byte[]? ParseSha256(string? digest)
    {
        const string prefix = "sha256:";
        if (digest is null || !digest.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || digest.Length != prefix.Length + 64)
        {
            return null;
        }

        try
        {
            return Convert.FromHexString(digest.AsSpan(prefix.Length));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static Uri? TrustedUri(string? text, string prefix) =>
        text is not null
        && text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
        && Uri.TryCreate(text, UriKind.Absolute, out var uri)
        && !text.Contains("..", StringComparison.Ordinal)
            ? uri
            : null;

    private static string? GetString(JsonObject o, string name) =>
        o[name] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    private static bool GetBool(JsonObject o, string name) =>
        o[name] is JsonValue v && v.TryGetValue<bool>(out var b) && b;
}
