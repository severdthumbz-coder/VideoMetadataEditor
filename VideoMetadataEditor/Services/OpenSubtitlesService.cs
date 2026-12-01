using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using VideoMetadataEditor.Models;

namespace VideoMetadataEditor.Services;

/// <summary>
/// OpenSubtitles REST API v1 client.
///
/// API base: https://api.opensubtitles.com/api/v1
/// Free tier: 5 downloads/day, 100 searches/day per API key.
/// Registration: opensubtitles.com (free account + generate API key in profile).
///
/// Auth: Api-Key header for search, Authorization: Bearer {token} for download.
/// The free tier does NOT require OAuth — Api-Key alone works for search and download.
/// </summary>
public class OpenSubtitlesService
{
    private const string Base = "https://api.opensubtitles.com/api/v1";

    private readonly HttpClient _http;

    public OpenSubtitlesService()
    {
        _http = new HttpClient();
        _http.DefaultRequestHeaders.UserAgent.ParseAdd(
            "VideoMetadataEditor/1.4 (contact@videometadataeditor.app)");
        _http.DefaultRequestHeaders.Accept
             .Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    // ── File hash (OpenSubtitles algorithm) ──────────────────────────────────

    /// <summary>
    /// Computes the OpenSubtitles file hash.
    /// Algorithm: XOR of every 8-byte chunk in the first and last 64KB of the file,
    /// then XOR with the file size (as uint64). Returns hex string.
    /// This is far more accurate than title-based search for exact subtitle matching.
    /// </summary>
    public static (string? hash, long fileSize) ComputeHash(string filePath)
    {
        const long chunkSize = 65536L; // 64KB
        try
        {
            var fileInfo = new FileInfo(filePath);
            var fileSize = fileInfo.Length;
            if (fileSize < chunkSize * 2) return (null, fileSize); // file too small

            ulong hash = (ulong)fileSize;

            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read,
                FileShare.ReadWrite, 65536, FileOptions.SequentialScan);

            // Single allocation outside both loops — avoids 16,384 heap allocs per call
            var buf = new byte[8];

            // First 64KB
            fs.Seek(0, SeekOrigin.Begin);
            for (long i = 0; i < chunkSize / 8; i++)
            {
                if (fs.Read(buf, 0, 8) != 8) break;
                hash += BitConverter.ToUInt64(buf, 0);
            }

            // Last 64KB
            fs.Seek(-chunkSize, SeekOrigin.End);
            for (long i = 0; i < chunkSize / 8; i++)
            {
                if (fs.Read(buf, 0, 8) != 8) break;
                hash += BitConverter.ToUInt64(buf, 0);
            }

            return (hash.ToString("x16"), fileSize);
        }
        catch { return (null, 0); }
    }

    // ── Search ────────────────────────────────────────────────────────────────

    public record SubtitleSearchResult(
        int    FileId,
        string FileName,
        string LanguageCode,    // "en"
        string LanguageName,    // "English"
        float  Rating,          // 0-10
        int    DownloadCount,
        bool   HearingImpaired,
        bool   ForeignPartsOnly, // = Forced
        string UploadedAt,
        string Release,         // source release name
        string Format,          // "srt", "ass" etc.
        int    SubfileId
    );

    /// <summary>Search for subtitles using IMDb ID (preferred) or title+year.</summary>
    public async Task<(List<SubtitleSearchResult> results, string? error)> SearchAsync(
        string apiKey,
        string? imdbId       = null,
        string? title        = null,
        string? year         = null,
        string? languages    = null,    // comma-separated ISO 639-1: "en,fr"
        bool   isEpisode     = false,
        int?   season        = null,
        int?   episode       = null,
        string? fileHash     = null,    // OpenSubtitles hash — preferred over title search
        long    fileSize     = 0,
        CancellationToken ct = default)
    {
        try
        {
            var qs = new System.Text.StringBuilder("?");

            // Hash search is most accurate — try it first if available
            if (!string.IsNullOrWhiteSpace(fileHash) && fileSize > 0)
            {
                qs.Append($"moviehash={fileHash}&");
            }
            else if (!string.IsNullOrWhiteSpace(imdbId))
            {
                // Strip "tt" prefix for the query, OpenSubtitles wants numeric
                var numericId = imdbId.TrimStart('t').TrimStart('T');
                if (long.TryParse(numericId, out _))
                    qs.Append($"imdb_id={numericId}&");
            }
            else if (!string.IsNullOrWhiteSpace(title))
            {
                qs.Append($"query={Uri.EscapeDataString(title)}&");
                if (!string.IsNullOrWhiteSpace(year)) qs.Append($"year={year}&");
            }

            if (!string.IsNullOrWhiteSpace(languages))
                qs.Append($"languages={Uri.EscapeDataString(languages)}&");

            if (isEpisode && season.HasValue) qs.Append($"season_number={season.Value}&");
            if (isEpisode && episode.HasValue) qs.Append($"episode_number={episode.Value}&");

            qs.Append("per_page=30");

            var url = $"{Base}/subtitles{qs}";
            using var resp = await SendWithRetryAsync(() =>
            {
                var req = new HttpRequestMessage(HttpMethod.Get, url);
                req.Headers.Add("Api-Key", apiKey);
                return req;
            }, ct);
            if (!resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadAsStringAsync(ct);
                return (new(), $"HTTP {(int)resp.StatusCode} — {body}");
            }

            var json = await resp.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            var data = doc.RootElement.GetProperty("data");

            var results = new List<SubtitleSearchResult>();
            foreach (var item in data.EnumerateArray())
            {
                try
                {
                    var attr  = item.GetProperty("attributes");
                    var files = attr.GetProperty("files");
                    if (files.GetArrayLength() == 0) continue;
                    var file  = files[0];

                    var langObj = attr.TryGetProperty("language", out var l)
                        ? l.GetString() ?? string.Empty : string.Empty;
                    var release = attr.TryGetProperty("release", out var rel)
                        ? rel.GetString() ?? string.Empty : string.Empty;
                    var rating  = attr.TryGetProperty("ratings", out var r)
                        ? (float)(r.GetDouble()) : 0f;
                    var dlCount = attr.TryGetProperty("download_count", out var dc)
                        ? dc.GetInt32() : 0;
                    var hi      = attr.TryGetProperty("hearing_impaired", out var hiP)
                        && hiP.GetBoolean();
                    var forced  = attr.TryGetProperty("foreign_parts_only", out var fp)
                        && fp.GetBoolean();
                    var uploaded = attr.TryGetProperty("upload_date", out var ud)
                        ? ud.GetString() ?? string.Empty : string.Empty;
                    var fmt     = file.TryGetProperty("ext", out var ext)
                        ? ext.GetString() ?? "srt" : "srt";
                    var fName   = file.TryGetProperty("file_name", out var fn)
                        ? fn.GetString() ?? string.Empty : string.Empty;
                    var fileId  = file.TryGetProperty("file_id", out var fi)
                        ? fi.GetInt32() : 0;
                    var subId   = item.TryGetProperty("id", out var sid)
                        ? int.TryParse(sid.GetString(), out var sidInt) ? sidInt : 0 : 0;

                    results.Add(new SubtitleSearchResult(
                        FileId:          fileId,
                        FileName:        fName,
                        LanguageCode:    langObj,
                        LanguageName:    LangName(langObj),
                        Rating:          rating,
                        DownloadCount:   dlCount,
                        HearingImpaired: hi,
                        ForeignPartsOnly:forced,
                        UploadedAt:      uploaded,
                        Release:         release,
                        Format:          fmt,
                        SubfileId:       subId
                    ));
                }
                catch { /* skip malformed entry */ }
            }

            return (results, null);
        }
        catch (OperationCanceledException) { return (new(), "Cancelled."); }
        catch (Exception ex)              { return (new(), Describe(ex)); }
    }

    // ── Network helpers (build 166) ──────────────────────────────────────────

    /// <summary>
    /// Sends a request, retrying ONCE after a short pause if the connection itself fails
    /// (TLS handshake reset, DNS hiccup, connection refused). Those were showing up as
    /// "The SSL connection could not be established" with no results — usually transient,
    /// sometimes caused by antivirus HTTPS scanning or a VPN. HTTP error responses
    /// (401, 429…) are NOT retried; they're returned to the caller as-is.
    /// A fresh HttpRequestMessage is built per attempt because one can't be sent twice.
    /// </summary>
    private async Task<HttpResponseMessage> SendWithRetryAsync(
        Func<HttpRequestMessage> makeRequest, CancellationToken ct)
    {
        try
        {
            return await _http.SendAsync(makeRequest(), ct);
        }
        // Not retried: certificate failures (AuthenticationException) — the same
        // certificate comes back every time, so a retry only adds a delay (build 167).
        catch (HttpRequestException ex) when (!ct.IsCancellationRequested
            && ex.InnerException is not System.Security.Authentication.AuthenticationException)
        {
            await Task.Delay(1500, ct);
            return await _http.SendAsync(makeRequest(), ct);
        }
    }

    /// <summary>
    /// Turns an exception into a message that actually says what went wrong. .NET's
    /// top-level text for TLS failures is just "…see inner exception", so walk the
    /// inner chain and append the distinct messages, plus a hint for the common causes.
    /// </summary>
    internal static string Describe(Exception ex)
    {
        var parts = new List<string>();
        for (var e = ex; e != null; e = e.InnerException)
        {
            var m = e.Message.Trim();
            if (m.EndsWith("see inner exception.", StringComparison.OrdinalIgnoreCase))
            {
                var cut = m.LastIndexOf(',');                 // drop the useless tail
                m = (cut > 0 ? m[..cut] : m[..^"see inner exception.".Length]).Trim();
            }
            if (m.Length > 0 && !parts.Contains(m)) parts.Add(m);
        }
        var text = string.Join(" → ", parts);

        if (ex is HttpRequestException)
        {
            // Build 167: a certificate the PC doesn't trust (UntrustedRoot, name mismatch,
            // revoked…) is NOT a temporary glitch — something between VME and the site is
            // presenting its own certificate. Say so, instead of "try again".
            var certProblem = text.Contains("certificate", StringComparison.OrdinalIgnoreCase)
                           || text.Contains("UntrustedRoot", StringComparison.OrdinalIgnoreCase)
                           || text.Contains("RemoteCertificate", StringComparison.OrdinalIgnoreCase);

            if (certProblem)
                text += "  (Something on this PC or network is intercepting the connection to " +
                        "api.opensubtitles.com and presenting a certificate Windows doesn't trust. " +
                        "Retrying won't help. Common causes: web/HTTPS protection in antivirus " +
                        "software, a DNS or ad blocker (AdGuard, Pi-hole, NextDNS, router filter) " +
                        "that blocks OpenSubtitles, or an opensubtitles entry in the Windows hosts " +
                        "file. Open https://api.opensubtitles.com in your browser — its certificate " +
                        "warning shows who issued the certificate, which names the program responsible.)";
            else if (text.Contains("SSL", StringComparison.OrdinalIgnoreCase))
                text += "  (Couldn't open a secure connection to api.opensubtitles.com. Usually temporary — " +
                        "try again in a minute. If it keeps happening, antivirus HTTPS/web scanning, a VPN " +
                        "or a firewall may be blocking that site.)";
        }
        return text;
    }

    // ── Download ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Downloads a subtitle file to disk.
    /// Returns the path of the saved file, or an error string.
    /// OpenSubtitles free tier: 5 downloads/day.
    /// </summary>
    public async Task<(string? savedPath, string? error)> DownloadAsync(
        string apiKey,
        int    fileId,
        string destinationFolder,
        string videoBaseFileName,
        string languageCode,
        string format,
        bool   isForced,
        bool   isHearingImpaired,
        CancellationToken ct = default)
    {
        try
        {
            // Step 1: Request a download link
            var body = JsonSerializer.Serialize(new { file_id = fileId });
            using var resp1 = await SendWithRetryAsync(() =>
            {
                var req1 = new HttpRequestMessage(HttpMethod.Post, $"{Base}/download")
                {
                    Content = new StringContent(body, Encoding.UTF8, "application/json")
                };
                req1.Headers.Add("Api-Key", apiKey);
                return req1;
            }, ct);
            if (!resp1.IsSuccessStatusCode)
            {
                var err = await resp1.Content.ReadAsStringAsync(ct);
                if (resp1.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                    return (null, "Daily download limit reached (5/day for free tier). Try tomorrow.");
                return (null, $"HTTP {(int)resp1.StatusCode} — {err}");
            }

            var json1 = await resp1.Content.ReadAsStringAsync(ct);
            using var doc1 = JsonDocument.Parse(json1);
            var link      = doc1.RootElement.GetProperty("link").GetString()!;
            var remaining = doc1.RootElement.TryGetProperty("remaining", out var rem)
                ? rem.GetInt32() : -1;

            // Step 2: Download the file from the link
            using var resp2 = await SendWithRetryAsync(() => new HttpRequestMessage(HttpMethod.Get, link), ct);
            resp2.EnsureSuccessStatusCode();

            var bytes = await resp2.Content.ReadAsByteArrayAsync(ct);

            // Build filename: VideoBase.{lang}.{forced.}{hi.}{ext}
            // Build 182: language and extension come from the API, so they're checked first
            // and the final path must stay inside the video's folder.
            var savedPath = ResolveSubtitlePath(destinationFolder, videoBaseFileName,
                                                languageCode, format, isForced, isHearingImpaired);

            await File.WriteAllBytesAsync(savedPath, bytes, ct);

            var remNote = remaining >= 0 ? $" ({remaining} downloads remaining today)" : string.Empty;
            return (savedPath, null);
        }
        catch (OperationCanceledException) { return (null, "Cancelled."); }
        catch (Exception ex)              { return (null, Describe(ex)); }
    }

    // ── Language name lookup ──────────────────────────────────────────────────

    private static readonly Dictionary<string, string> LangNames =
        new(StringComparer.OrdinalIgnoreCase)
        {
            {"en","English"},  {"fr","French"},   {"de","German"},   {"es","Spanish"},
            {"it","Italian"},  {"pt","Portuguese"},{"ja","Japanese"}, {"ko","Korean"},
            {"zh","Chinese"},  {"ru","Russian"},   {"ar","Arabic"},   {"nl","Dutch"},
            {"sv","Swedish"},  {"da","Danish"},    {"fi","Finnish"},  {"no","Norwegian"},
            {"pl","Polish"},   {"cs","Czech"},     {"sk","Slovak"},   {"hu","Hungarian"},
            {"ro","Romanian"}, {"tr","Turkish"},   {"he","Hebrew"},   {"hi","Hindi"},
            {"th","Thai"},     {"vi","Vietnamese"},{"id","Indonesian"},{"ms","Malay"},
            {"uk","Ukrainian"},{"bg","Bulgarian"}, {"hr","Croatian"}, {"sr","Serbian"},
            {"ca","Catalan"},  {"el","Greek"},     {"fa","Persian"},  {"lt","Lithuanian"},
        };

    private static string LangName(string code) =>
        LangNames.TryGetValue(code, out var n) ? n : code.ToUpperInvariant();

    // ── Subtitle file naming (build 182) ─────────────────────────────────────

    private static readonly System.Text.RegularExpressions.Regex LanguageRx =
        new(@"^[A-Za-z]{2,3}(-[A-Za-z0-9]{2,4})?$", System.Text.RegularExpressions.RegexOptions.Compiled);
    private static readonly System.Text.RegularExpressions.Regex ExtensionRx =
        new(@"^[A-Za-z0-9]{1,5}$", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>
    /// "Movie.en.forced.hi.srt"-style name. A language code that isn't a plain code
    /// ("en", "pt-BR", "zh-CN") is left out, and an odd extension becomes "srt".
    /// </summary>
    internal static string BuildSubtitleFileName(string videoBaseFileName, string? languageCode,
        string? format, bool isForced, bool isHearingImpaired, int copy = 0)
    {
        var sb = new StringBuilder(videoBaseFileName);
        var lang = languageCode?.Trim();
        if (!string.IsNullOrEmpty(lang) && LanguageRx.IsMatch(lang)) sb.Append('.').Append(lang);
        if (isForced)          sb.Append(".forced");
        if (isHearingImpaired) sb.Append(".hi");
        if (copy > 0)          sb.Append('_').Append(copy);
        var ext = (format ?? string.Empty).Trim().TrimStart('.');
        sb.Append('.').Append(ExtensionRx.IsMatch(ext) ? ext : "srt");
        return sb.ToString();
    }

    /// <summary>
    /// Full path for a downloaded subtitle: inside <paramref name="destinationFolder"/>, never
    /// overwriting an existing file (adds _1, _2 … before the extension).
    /// </summary>
    internal static string ResolveSubtitlePath(string destinationFolder, string videoBaseFileName,
        string? languageCode, string? format, bool isForced, bool isHearingImpaired)
    {
        var root = Path.GetFullPath(destinationFolder);
        var rootWithSep = Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar;
        for (int copy = 0; copy < 1000; copy++)
        {
            var name = BuildSubtitleFileName(videoBaseFileName, languageCode, format, isForced, isHearingImpaired, copy);
            var full = Path.GetFullPath(Path.Combine(root, name));
            if (!full.StartsWith(rootWithSep, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The subtitle's file name would put it outside the video's folder.");
            if (!File.Exists(full)) return full;
        }
        throw new IOException("Too many subtitle files with this name already exist in the folder.");
    }
}
