using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace VideoMetadataEditor.Services;

/// <summary>
/// Checks downloaded tools (ffmpeg, MKVToolNix, fpcalc, 7zr) against the SHA-256 their
/// publisher lists, before anything is installed (build 184). Before this, VME ran
/// whatever arrived.
///
/// Where the checksum comes from:
///   • GitHub releases (BtbN ffmpeg, Chromaprint fpcalc, 7-Zip's 7zr.exe): the "digest"
///     GitHub's API gives for each release file ("sha256:…").
///   • gyan.dev ffmpeg and MKVToolNix: the ".sha256" file published next to the download.
///
/// A mismatch always stops the install. When the publisher gives no checksum at all (an
/// old GitHub upload, or the checksum file can't be fetched) the install goes ahead as
/// before and the log says it wasn't verified. WPF-free so it's unit-tested.
/// </summary>
public static class DownloadVerifier
{
    public enum Outcome { Verified, NoChecksum, Mismatch }

    private static readonly Regex Sha256Rx = new(@"(?<![0-9A-Fa-f])[0-9A-Fa-f]{64}(?![0-9A-Fa-f])", RegexOptions.Compiled);

    /// <summary>
    /// The SHA-256 in a GitHub digest ("sha256:ab12…"), a ".sha256" file ("ab12…" or
    /// "ab12…  name.zip") or a checksum list. With <paramref name="fileName"/> and a
    /// list of several files, takes the line for that file. Lower-case hex, or null.
    /// </summary>
    public static string? ParseSha256(string? text, string? fileName = null)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var t = text.Trim();
        if (t.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) t = t[7..];

        if (!string.IsNullOrEmpty(fileName))
        {
            foreach (var line in t.Split('\n'))
            {
                var l = line.Trim();
                if (!l.EndsWith(fileName, StringComparison.OrdinalIgnoreCase)) continue;
                var m = Sha256Rx.Match(l);
                if (m.Success) return m.Value.ToLowerInvariant();
            }
        }

        var all = Sha256Rx.Matches(t);
        // Several hashes and none for this file: don't guess which one applies.
        if (all.Count != 1) return null;
        return all[0].Value.ToLowerInvariant();
    }

    /// <summary>SHA-256 of the bytes, lower-case hex.</summary>
    public static string Sha256Hex(ReadOnlySpan<byte> data) => Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();

    /// <summary>SHA-256 of a file, lower-case hex.</summary>
    public static async Task<string> Sha256HexAsync(string path, CancellationToken ct = default)
    {
        await using var fs = File.OpenRead(path);
        return Convert.ToHexString(await SHA256.HashDataAsync(fs, ct)).ToLowerInvariant();
    }

    /// <summary>Compares, and logs the result. <paramref name="what"/> names the download, e.g. "ffmpeg 8.1".</summary>
    public static Outcome Check(string? expected, string actual, string what)
    {
        if (string.IsNullOrEmpty(expected))
        {
            LogService.Warn("Tools", $"{what}: the publisher gives no checksum for this download — installed without verifying it",
                $"SHA-256 {actual}");
            return Outcome.NoChecksum;
        }
        if (string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase))
        {
            LogService.Info("Tools", $"{what}: download verified (SHA-256 matches the publisher's)", $"SHA-256 {actual}");
            return Outcome.Verified;
        }
        LogService.Error("Tools", $"{what}: the download doesn't match the publisher's checksum — nothing was installed",
            $"Expected {expected}{Environment.NewLine}Got      {actual}");
        return Outcome.Mismatch;
    }

    /// <summary>What to tell the user when <see cref="Check"/> returned Mismatch.</summary>
    public static string MismatchMessage(string what) =>
        $"The {what} download didn't match the publisher's checksum, so it wasn't installed. " +
        "It may have been damaged on the way — try again later.";

    /// <summary>
    /// Fetches a published ".sha256" file and returns its hash, or null when it can't be
    /// read (the caller then installs unverified, as before, and the log says so).
    /// </summary>
    public static async Task<string?> FetchSha256Async(HttpClient http, string url, string? fileName, CancellationToken ct)
    {
        try
        {
            using var resp = await http.GetAsync(url, ct);
            if (!resp.IsSuccessStatusCode)
            {
                LogService.Debug("Tools", $"Checksum file not available (HTTP {(int)resp.StatusCode})", url);
                return null;
            }
            return ParseSha256(await resp.Content.ReadAsStringAsync(ct), fileName);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            LogService.Debug("Tools", $"Checksum file couldn't be read: {ex.Message}", url);
            return null;
        }
    }

    /// <summary>The "digest" GitHub's API gives for a release file, as hex, or null.</summary>
    public static string? GitHubDigest(System.Text.Json.JsonElement asset) =>
        asset.TryGetProperty("digest", out var d) && d.ValueKind == System.Text.Json.JsonValueKind.String
            ? ParseSha256(d.GetString())
            : null;
}
