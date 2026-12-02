using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using InputInspector.Core;

namespace InputInspector.App.Services;

/// <summary>A message for the user when the program cannot update itself. Nothing was changed then.</summary>
public sealed class UpdateException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// Self-update from GitHub Releases, only after the user clicks "Check for Updates" and then "Update Now":
/// download next to the .exe, SHA-256 check, swap the files, start the new version, close this one (family rule 14).
/// </summary>
public static class ProgramUpdate
{
    /// <summary>The new version gets this argument, so it can say that the update worked.</summary>
    public const string UpdatedArgument = "--updated";

    private const string OldSuffix = ".old", TempSuffix = ".update";

    public static bool JustUpdated { get; set; }

    private static HttpClient Client(TimeSpan timeout)
    {
        var http = new HttpClient { Timeout = timeout };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("InputInspector/" + AppData.Version);
        return http;
    }

    /// <summary>The newest release, or null when none is published yet.</summary>
    public static async Task<ReleaseInfo?> CheckAsync()
    {
        Log.Info("update", "Check");
        try
        {
            using var http = Client(TimeSpan.FromSeconds(20));
            using var response = await http.GetAsync(Updates.LatestUrl);
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
            if (!response.IsSuccessStatusCode) throw new UpdateException("GitHub did not answer. Try again later.");
            var release = Updates.FromGitHubJson(await response.Content.ReadAsStringAsync());
            if (release.Sha256 is null && release.ShaFileUrl is { } shaUrl)
                release = release with { Sha256 = Updates.ShaFromText(await http.GetStringAsync(shaUrl)) };
            Log.Info("update", $"Newest {release.Version}");
            return release;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new UpdateException("Input Inspector could not reach GitHub. Check your internet connection and try again.", ex);
        }
        catch (InvalidDataException ex)
        {
            throw new UpdateException("The release information is damaged. Try again later.", ex);
        }
    }

    public static void OpenReleasesPage() => Process.Start(new ProcessStartInfo(Updates.ReleasesPage) { UseShellExecute = true });

    /// <summary>Downloads, checks and installs the release, then starts the new version. The caller closes this one.</summary>
    public static async Task InstallAsync(ReleaseInfo release, IProgress<double> progress)
    {
        var exe = Environment.ProcessPath ?? throw new UpdateException("Input Inspector cannot find its own file.");
        var dir = Path.GetDirectoryName(exe)!;
        if (release.Sha256 is null)
            throw new UpdateException("This release has no checksum, so the download cannot be checked. Use the download page instead.");
        if (!CanWrite(dir))
            throw new UpdateException("Input Inspector is in a folder that Windows protects. Move InputInspector.exe to your Desktop or " +
                                      "Documents and try again, or use the download page.");

        var temp = exe + TempSuffix;
        try
        {
            using var http = Client(TimeSpan.FromMinutes(15));
            using var response = await http.GetAsync(release.DownloadUrl, HttpCompletionOption.ResponseHeadersRead);
            if (!response.IsSuccessStatusCode) throw new UpdateException("The download is not available. Try again later.");
            var total = response.Content.Headers.ContentLength ?? release.Size;
            await using (var input = await response.Content.ReadAsStreamAsync())
            await using (var output = File.Create(temp))
            using (var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
                var buffer = new byte[81920];
                long done = 0;
                int read;
                while ((read = await input.ReadAsync(buffer)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0, read));
                    sha.AppendData(buffer, 0, read);
                    done += read;
                    if (total is > 0) progress.Report(Math.Min(1.0, done / (double)total.Value));
                }
                if (Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant() != release.Sha256)
                    throw new UpdateException("The download did not pass the checksum test. It was deleted and nothing was changed.");
            }
        }
        catch (Exception ex) when (ex is UpdateException or HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException)
        {
            TryDelete(temp);
            if (ex is UpdateException) throw;
            throw new UpdateException("The download stopped. Check your internet connection and try again.", ex);
        }

        // A running program cannot overwrite its own file, but it can rename it.
        var old = exe + OldSuffix;
        try
        {
            TryDelete(old);
            File.Move(exe, old);
            try { File.Move(temp, exe); }
            catch { File.Move(old, exe); throw; }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TryDelete(temp);
            throw new UpdateException("Input Inspector could not replace its file. Close other copies and try again.", ex);
        }
        Log.Info("update", $"Installed {release.Version}, starting it");
        try { Process.Start(new ProcessStartInfo(exe, UpdatedArgument) { UseShellExecute = true, WorkingDirectory = dir }); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            throw new UpdateException("The update is installed, but the new version did not start. Close this window and start Input Inspector again.", ex);
        }
    }

    /// <summary>After an update: removes the old file (the old copy may still be closing, so it tries for a few seconds).</summary>
    public static void CleanUpAfterUpdate()
    {
        if (Environment.ProcessPath is not { } exe) return;
        _ = Task.Run(async () =>
        {
            for (var i = 0; i < 15 && (File.Exists(exe + OldSuffix) || File.Exists(exe + TempSuffix)); i++)
            {
                TryDelete(exe + OldSuffix);
                TryDelete(exe + TempSuffix);
                await Task.Delay(1000);
            }
        });
    }

    private static bool CanWrite(string dir)
    {
        try
        {
            using (File.Create(Path.Combine(dir, ".inspector-write-test"), 1, FileOptions.DeleteOnClose)) { }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
