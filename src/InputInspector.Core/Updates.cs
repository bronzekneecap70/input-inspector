using System.Text.Json;

namespace InputInspector.Core;

/// <summary>A published version: the .exe download and its SHA-256 checksum.</summary>
public sealed record ReleaseInfo(string Version, string DownloadUrl, string? Sha256, long? Size, string PageUrl)
{
    /// <summary>A ".sha256" file on the release, used when GitHub gives no digest.</summary>
    public string? ShaFileUrl { get; init; }
}

/// <summary>
/// Updates come from the program's GitHub Releases page. The program asks only when the user clicks
/// "Check for Updates", and installs only after a yes and a checksum match.
/// </summary>
public static class Updates
{
    public const string Repository = "bronzekneecap70/input-inspector";
    public const string LatestUrl = $"https://api.github.com/repos/{Repository}/releases/latest";
    public const string ReleasesPage = $"https://github.com/{Repository}/releases/latest";
    public const string AssetName = "InputInspector.exe";

    /// <summary>True when <paramref name="candidate"/> is a higher version than <paramref name="current"/> ("v1.2.0" works too).</summary>
    public static bool IsNewer(string candidate, string current) =>
        Parse(candidate) is { } a && Parse(current) is { } b && a > b;

    public static Version? Parse(string text)
    {
        var t = text.Trim().TrimStart('v', 'V');
        var dash = t.IndexOfAny(new[] { '-', '+' });
        if (dash >= 0) t = t[..dash];
        return Version.TryParse(t.Count(c => c == '.') == 0 ? t + ".0" : t, out var v) ? v : null;
    }

    /// <summary>Reads the GitHub "latest release" answer. The checksum is the asset's digest, or a .sha256 file next to it.</summary>
    public static ReleaseInfo FromGitHubJson(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var tag = root.GetProperty("tag_name").GetString() ?? throw new InvalidDataException("No version.");
            var page = root.TryGetProperty("html_url", out var h) ? h.GetString() ?? ReleasesPage : ReleasesPage;
            string? url = null, sha = null, shaFile = null;
            long? size = null;
            foreach (var asset in root.GetProperty("assets").EnumerateArray())
            {
                var name = asset.GetProperty("name").GetString();
                if (string.Equals(name, AssetName, StringComparison.OrdinalIgnoreCase))
                {
                    url = asset.GetProperty("browser_download_url").GetString();
                    size = asset.TryGetProperty("size", out var s) ? s.GetInt64() : null;
                    if (asset.TryGetProperty("digest", out var d) && d.GetString() is { } digest && digest.StartsWith("sha256:"))
                        sha = digest["sha256:".Length..].ToLowerInvariant();
                }
                else if (string.Equals(name, AssetName + ".sha256", StringComparison.OrdinalIgnoreCase))
                {
                    shaFile = asset.GetProperty("browser_download_url").GetString();
                }
            }
            if (url is null) throw new InvalidDataException("The release has no program file.");
            return new ReleaseInfo(tag.TrimStart('v', 'V'), url, sha, size, page) { ShaFileUrl = shaFile };
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new InvalidDataException("The release answer is damaged.", ex);
        }
    }

    /// <summary>The checksum from a ".sha256" file ("hash  name" or just the hash).</summary>
    public static string? ShaFromText(string text)
    {
        var first = text.Trim().Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return first is { Length: 64 } && first.All(Uri.IsHexDigit) ? first.ToLowerInvariant() : null;
    }
}
