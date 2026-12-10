using System.Diagnostics;
using System.Net.Http.Headers;
using Clip2Table.Core.Updates;

namespace Clip2Table.Updates;

/// <summary>
/// Finds newer releases on GitHub and replaces the running exe with one. Windows lets a running exe be
/// renamed but not overwritten, so the swap is: write <c>.new</c>, rename self to <c>.old</c>, rename
/// <c>.new</c> into place, start it. The new instance deletes <c>.old</c> once the old process is gone.
/// </summary>
internal sealed class AppUpdater : IDisposable
{
    /// <summary>Tells a new instance that the previous version is still exiting and holds the single-instance lock.</summary>
    public const string AfterUpdateArgument = "--after-update";

    private const string Repository = "PolarbearDK/Clip2Table";
    private const string AssetName = "Clip2Table.exe";
    private const long MaxDownloadBytes = 200L * 1024 * 1024;
    private static readonly Uri LatestReleaseUri = new($"https://api.github.com/repos/{Repository}/releases/latest");

    private readonly HttpClient http;

    public AppUpdater()
    {
        http = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(60),
            MaxResponseContentBufferSize = MaxDownloadBytes,
        };

        // GitHub's API rejects requests without a User-Agent.
        http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Clip2Table", CurrentVersion.ToString()));
    }

    public static ReleaseVersion CurrentVersion { get; } =
        ReleaseVersion.TryParse(GitVersionInformation.SemVer) ?? new ReleaseVersion(0, 0, 0);

    /// <summary>
    /// True only for the published single-file exe. A build output folder holds Clip2Table.dll and its
    /// dependencies beside the exe, and replacing the exe alone there would break it.
    /// </summary>
    public static bool CanSelfUpdate =>
        Environment.ProcessPath is { } path
        && Path.GetFileName(path).Equals(AssetName, StringComparison.OrdinalIgnoreCase)
        && !File.Exists(Path.Combine(AppContext.BaseDirectory, "Clip2Table.dll"));

    /// <summary>Returns the latest release if it is newer than this build, otherwise null.</summary>
    public async Task<ReleaseInfo?> GetNewerReleaseAsync(CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, LatestReleaseUri);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var release = ReleaseInfo.Parse(await response.Content.ReadAsStringAsync(ct), Repository, AssetName);
        return release is not null && release.Version.IsNewerThan(CurrentVersion) ? release : null;
    }

    /// <summary>Downloads the exe and checks it against the size and SHA-256 that GitHub reported.</summary>
    /// <exception cref="InvalidDataException">The download doesn't match.</exception>
    public async Task<byte[]> DownloadAsync(ReleaseAsset asset, CancellationToken ct)
    {
        if (asset.Size > MaxDownloadBytes)
        {
            throw new InvalidDataException("The update is unexpectedly large.");
        }

        var data = await http.GetByteArrayAsync(asset.DownloadUrl, ct);
        if (!asset.Matches(data))
        {
            throw new InvalidDataException("The downloaded update failed its integrity check.");
        }

        return data;
    }

    /// <summary>
    /// Swaps <paramref name="exe"/> in for the running exe and starts it. On failure the original is put back
    /// and the exception propagates. On success the caller must exit promptly.
    /// </summary>
    /// <exception cref="UnauthorizedAccessException">The exe's folder isn't writable, e.g. under Program Files.</exception>
    public static void InstallAndRestart(byte[] exe)
    {
        var current = Environment.ProcessPath ?? throw new InvalidOperationException("Can't locate the running exe.");
        var staged = current + ".new";
        var old = current + ".old";

        File.WriteAllBytes(staged, exe);
        File.Move(current, old, overwrite: true);
        try
        {
            File.Move(staged, current);
            Process.Start(new ProcessStartInfo(current, AfterUpdateArgument) { UseShellExecute = false })?.Dispose();
        }
        catch (Exception)
        {
            RollBack(current, old);
            throw;
        }
    }

    /// <summary>Deletes what an earlier update left behind. Errors are ignored; the next start tries again.</summary>
    public static void CleanUpPreviousUpdate()
    {
        if (!CanSelfUpdate || Environment.ProcessPath is not { } current)
        {
            return;
        }

        foreach (var leftover in new[] { current + ".old", current + ".new" })
        {
            try
            {
                File.Delete(leftover);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Trace.WriteLine($"Clip2Table: couldn't delete {leftover}: {ex.Message}");
            }
        }
    }

    private static void RollBack(string current, string old)
    {
        try
        {
            File.Move(old, current, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Trace.WriteLine($"Clip2Table: rolling back a failed update failed: {ex}");
        }
    }

    public void Dispose() => http.Dispose();
}
