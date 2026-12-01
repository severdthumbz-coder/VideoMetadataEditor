using System.IO;
using System.Text.Json;
using VideoMetadataEditor.Models;

namespace VideoMetadataEditor.Services;

/// <summary>
/// Keeps the watch-folder review queue in "review.json" next to the EXE (build 185), so
/// files waiting for you to pick a match are still waiting after VME restarts. Before,
/// the queue lived only in memory and closing VME emptied it.
///
/// Entries are matched back to files as they're loaded into the Files panel. Entries
/// whose file no longer exists, or that are older than <see cref="MaxAgeDays"/>, are
/// dropped on load. WPF-free so it's unit-tested.
/// </summary>
public static class ReviewQueueStore
{
    public const int MaxAgeDays = 60;

    /// <summary>Override for tests. Defaults to review.json next to the EXE.</summary>
    public static string FilePath { get; set; } = Path.Combine(AppContext.BaseDirectory, "review.json");

    public sealed class Entry
    {
        public string FilePath { get; set; } = string.Empty;
        public bool   IsEpisode { get; set; }
        public int?   Season    { get; set; }
        public int?   Episode   { get; set; }
        public string Query     { get; set; } = string.Empty;
        public string Year      { get; set; } = string.Empty;
        public string Reason    { get; set; } = string.Empty;
        public List<SearchResult> Candidates { get; set; } = new();
        /// <summary>The candidate that was selected (TMDB/AniList ID + source).</summary>
        public string? SelectedId     { get; set; }
        public string? SelectedSource { get; set; }
        public DateTime Added { get; set; } = DateTime.Now;
    }

    private static readonly object Gate = new();
    private static long _lastWritten = -1;
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    /// <summary>Saved entries whose file still exists, newest last. Never throws.</summary>
    public static List<Entry> Load()
    {
        try
        {
            lock (Gate)
            {
                if (!File.Exists(FilePath)) return new();
                var list = JsonSerializer.Deserialize<List<Entry>>(File.ReadAllText(FilePath), Json) ?? new();
                var cutoff = DateTime.Now.AddDays(-MaxAgeDays);
                return list.Where(e => !string.IsNullOrWhiteSpace(e.FilePath)
                                       && e.Added >= cutoff
                                       && File.Exists(e.FilePath))
                           .ToList();
            }
        }
        catch (Exception ex)
        {
            LogService.Warn("Watch", $"The saved review queue couldn't be read ({ex.Message}) — starting with an empty queue", null, FilePath);
            return new();
        }
    }

    /// <summary>
    /// Writes the queue. <paramref name="version"/> increases with every change; a save
    /// that arrives after a newer one has been written is ignored, so saves running on
    /// background threads can't put an older queue back. An empty queue removes the file.
    /// </summary>
    public static void Save(IReadOnlyList<Entry> entries, long version)
    {
        try
        {
            lock (Gate)
            {
                if (version <= _lastWritten) return;
                _lastWritten = version;
                if (entries.Count == 0)
                {
                    if (File.Exists(FilePath)) File.Delete(FilePath);
                    return;
                }
                var dir = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(entries, Json));
                File.Move(tmp, FilePath, overwrite: true);
            }
        }
        catch (Exception ex)
        {
            LogService.Debug("Watch", $"Couldn't save the review queue: {ex.Message}", null, FilePath);
        }
    }

    /// <summary>Tests: forget the last written version.</summary>
    internal static void ResetForTests() { lock (Gate) _lastWritten = -1; }
}
