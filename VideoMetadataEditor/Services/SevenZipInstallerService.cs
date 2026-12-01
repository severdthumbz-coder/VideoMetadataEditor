using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace VideoMetadataEditor.Services;

/// <summary>
/// Downloads the official 7-Zip standalone console (7zr.exe) into the portable
/// native\ folder, so VME can extract .7z archives (e.g. MKVToolNix) even when
/// the user has no system 7-Zip installed.
///
/// 7zr.exe is a single self-contained executable (~0.5 MB) published at a stable
/// URL — no archive to unpack, so this is a direct download of the .exe itself.
/// Reuses the hardened pattern: in-memory download, atomic temp→replace,
/// Mark-of-the-Web stripping, settle delay, and a post-install sanity run.
/// </summary>
public static class SevenZipInstallerService
{
    private const string ZrDownloadUrl = "https://www.7-zip.org/a/7zr.exe";
    // Build 184: 7-Zip publishes 7zr.exe on its official GitHub releases too (7-zip.org's
    // download page links there). GitHub gives a SHA-256 for it, so that's tried first.
    private const string GitHubApiUrl = "https://api.github.com/repos/ip7z/7zip/releases/latest";
    private const string UserAgent =
        "VideoMetadataEditor/1.4 (7zr auto-installer; contact@videometadataeditor.app)";

    private static readonly HttpClient _http = new()
    {
        Timeout = TimeSpan.FromSeconds(60),
        DefaultRequestHeaders = { { "User-Agent", UserAgent } }
    };

    public enum InstallResult { Installed, Updated, AlreadyPresent, Failed }

    /// <summary>Path VME installs 7zr.exe to.</summary>
    public static string NativeZrPath => Path.Combine(NativeLibraryExtractor.NativeDir, "7zr.exe");

    /// <summary>
    /// Downloads 7zr.exe into native\ (overwriting any existing copy) and verifies it runs.
    /// 7-Zip doesn't publish a machine-readable version endpoint for 7zr, so there's no
    /// remote-version check — this always fetches the current published 7zr.exe.
    /// </summary>
    public static async Task<(InstallResult result, string message)> DownloadAsync(
        IProgress<(int pct, string status)>? progress = null, CancellationToken ct = default)
    {
        var existed = File.Exists(NativeZrPath);
        progress?.Report((5, existed ? "Updating 7zr.exe…" : "Downloading 7zr.exe…"));

        try
        {
            var (downloadUrl, expected, version) = await ResolveDownloadAsync(ct);
            using var resp = await _http.GetAsync(
                downloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
            resp.EnsureSuccessStatusCode();

            var total    = resp.Content.Headers.ContentLength ?? 0L;
            var received = 0L;
            using var mem = new MemoryStream(total > 0 ? (int)total : 1024 * 1024);
            await using (var http = await resp.Content.ReadAsStreamAsync(ct))
            {
                var buffer = new byte[65536];
                int read;
                while ((read = await http.ReadAsync(buffer, ct)) > 0)
                {
                    mem.Write(buffer, 0, read);
                    received += read;
                    if (total > 0)
                        progress?.Report(((int)(5 + received * 80 / total),
                            $"Downloading… {received / 1024.0:F0}/{total / 1024.0:F0} KB"));
                }
            }

            // Build 184: check against GitHub's SHA-256 before replacing anything.
            var what   = version == null ? "7zr.exe" : $"7zr.exe {version}";
            var actual = DownloadVerifier.Sha256Hex(mem.GetBuffer().AsSpan(0, (int)mem.Length));
            if (DownloadVerifier.Check(expected, actual, what) == DownloadVerifier.Outcome.Mismatch)
                return (InstallResult.Failed, DownloadVerifier.MismatchMessage(what));

            Directory.CreateDirectory(NativeLibraryExtractor.NativeDir);
            var tempDest = NativeZrPath + ".tmp";
            await File.WriteAllBytesAsync(tempDest, mem.ToArray(), ct);
            File.Move(tempDest, NativeZrPath, overwrite: true);

            // Strip Mark-of-the-Web so SmartScreen/AppLocker doesn't block execution.
            try { File.Delete(NativeZrPath + ":Zone.Identifier"); } catch { }
            await Task.Delay(300, ct);

            progress?.Report((92, "Verifying 7zr.exe…"));
            if (!await VerifyAsync(NativeZrPath))
                return (InstallResult.Failed,
                    "7zr.exe was downloaded to native\\ but verification failed. " +
                    "Try right-click → Properties → Unblock, or add an antivirus exclusion for native\\.");

            SevenZipService.Redetect();
            var msg = existed ? "✓ 7zr.exe updated." : "✓ 7zr.exe installed.";
            progress?.Report((100, msg));
            return (existed ? InstallResult.Updated : InstallResult.Installed, msg);
        }
        catch (OperationCanceledException) { return (InstallResult.Failed, "Cancelled."); }
        catch (Exception ex)              { return (InstallResult.Failed, ex.Message); }
    }

    /// <summary>
    /// 7zr.exe from 7-Zip's latest GitHub release, with GitHub's SHA-256 for it. If GitHub
    /// can't be reached (or the release has no 7zr.exe), the 7-zip.org link is used as
    /// before, without a checksum.
    /// </summary>
    private static async Task<(string url, string? sha256, string? version)> ResolveDownloadAsync(CancellationToken ct)
    {
        try
        {
            using var resp = await _http.GetAsync(GitHubApiUrl, ct);
            if (resp.IsSuccessStatusCode)
            {
                using var doc = System.Text.Json.JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
                var tag = doc.RootElement.TryGetProperty("tag_name", out var t) ? t.GetString() : null;
                foreach (var asset in doc.RootElement.GetProperty("assets").EnumerateArray())
                {
                    if (!string.Equals(asset.GetProperty("name").GetString(), "7zr.exe", StringComparison.OrdinalIgnoreCase))
                        continue;
                    var url = asset.GetProperty("browser_download_url").GetString();
                    if (!string.IsNullOrEmpty(url))
                        return (url, DownloadVerifier.GitHubDigest(asset), tag);
                }
            }
            LogService.Debug("Tools", $"7zr.exe: not found on 7-Zip's GitHub releases (HTTP {(int)resp.StatusCode}) — using 7-zip.org");
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            LogService.Debug("Tools", $"7zr.exe: GitHub lookup failed ({ex.Message}) — using 7-zip.org");
        }
        return (ZrDownloadUrl, null, null);
    }

    private static async Task<bool> VerifyAsync(string path)
    {
        try
        {
            using var proc = new System.Diagnostics.Process
            {
                StartInfo = new System.Diagnostics.ProcessStartInfo(path)
                {
                    UseShellExecute = false, RedirectStandardOutput = true,
                    RedirectStandardError = true, CreateNoWindow = true
                }
            };
            proc.Start();
            // 7zr.exe with no args prints its banner then usage; a clean start is enough.
            _ = await proc.StandardOutput.ReadToEndAsync();
            await proc.WaitForExitAsync();
            return true;
        }
        catch { return false; }
    }
}
