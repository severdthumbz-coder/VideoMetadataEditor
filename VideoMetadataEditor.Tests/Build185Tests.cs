using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using VideoMetadataEditor.Models;
using VideoMetadataEditor.Services;
using Xunit;

namespace VideoMetadataEditor.Tests;

/// <summary>Build 185: undo checks the file, the review queue is saved, the log file is written in the background.</summary>
[Collection("OperationJournal")]   // swaps the history file and the log folder
public class Build185Tests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "vme185_" + Guid.NewGuid().ToString("N"));
    private readonly string _origJournal = OperationJournal.FilePath;
    private readonly string _origReview  = ReviewQueueStore.FilePath;
    private readonly string _origLogDir  = LogService.Directory;

    public Build185Tests()
    {
        Directory.CreateDirectory(_dir);
        OperationJournal.FilePath = Path.Combine(_dir, "history.jsonl");
        ReviewQueueStore.FilePath = Path.Combine(_dir, "review.json");
        ReviewQueueStore.ResetForTests();
        LogService.Close();
        LogService.Directory = Path.Combine(_dir, "logs");
    }

    public void Dispose()
    {
        LogService.Close();
        LogService.Directory  = _origLogDir;
        OperationJournal.FilePath = _origJournal;
        ReviewQueueStore.FilePath = _origReview;
        ReviewQueueStore.ResetForTests();
        try { Directory.Delete(_dir, true); } catch { }
    }

    private string Touch(string name, string content)
    {
        var p = Path.Combine(_dir, name);
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllText(p, content);
        return p;
    }

    // ── Undo identity ─────────────────────────────────────────────────────────

    private OperationJournal.Record RenameRecorded(out string from, out string to)
    {
        from = Path.Combine(_dir, "a.mp4");
        to   = Touch("A (2020).mp4", "0123456789");
        OperationJournal.Note("Rename", from, to);
        return OperationJournal.Load().First();
    }

    [Fact]
    public void Note_RecordsTheSize_ForReversibleChanges()
    {
        var rec = RenameRecorded(out _, out _);
        Assert.Equal(10, rec.Items[0].Size);
        Assert.Empty(OperationJournal.ChangedSince(rec));
    }

    [Fact]
    public void ChangedFile_IsFlagged_AndLeftWhenAsked()
    {
        var rec = RenameRecorded(out var from, out var to);
        File.WriteAllText(to, "a different, longer file");

        var changed = OperationJournal.ChangedSince(rec);
        Assert.Single(changed);
        Assert.Equal(10, changed[0].item.Size);

        var outcome = OperationJournal.Undo(rec, includeChanged: false);
        Assert.Equal(0, outcome.Restored);
        Assert.Contains(outcome.Skipped, s => s.Contains("has changed since"));
        Assert.True(File.Exists(to));
        Assert.False(File.Exists(from));
    }

    [Fact]
    public void ChangedFile_IsPutBack_WhenConfirmed()
    {
        var rec = RenameRecorded(out var from, out var to);
        File.WriteAllText(to, "re-embedded: bigger now");
        var outcome = OperationJournal.Undo(rec, includeChanged: true);
        Assert.Equal(1, outcome.Restored);
        Assert.True(File.Exists(from));
    }

    [Fact]
    public void OldEntries_WithoutSize_AreUndoneAsBefore()
    {
        var from = Path.Combine(_dir, "b.mp4");
        var to   = Touch("B (2021).mp4", "xyz");
        File.WriteAllText(OperationJournal.FilePath,
            "{\"Kind\":\"Rename\",\"Summary\":\"old\",\"Items\":[{\"From\":" + System.Text.Json.JsonSerializer.Serialize(from) +
            ",\"To\":" + System.Text.Json.JsonSerializer.Serialize(to) + ",\"Kind\":\"Rename\"}]}" + Environment.NewLine);
        var rec = OperationJournal.Load().First();
        Assert.Null(rec.Items[0].Size);
        Assert.Empty(OperationJournal.ChangedSince(rec));
        Assert.Equal(1, OperationJournal.Undo(rec, includeChanged: false).Restored);
    }

    // ── Review queue ──────────────────────────────────────────────────────────

    private static ReviewQueueStore.Entry E(string path, DateTime? added = null) => new()
    {
        FilePath = path, Query = "One Last Shot", Year = "2026", Reason = "2 entries are called \"One Last Shot\" (2026)",
        Candidates = new List<SearchResult>
        {
            new() { Title = "One Last Shot", Year = "2026", TmdbId = "1607127" },
            new() { Title = "One Last Shot", Year = "2026", TmdbId = "1826133" },
        },
        SelectedId = "1826133", SelectedSource = "TMDB", Added = added ?? DateTime.Now,
    };

    [Fact]
    public void ReviewQueue_RoundTrips()
    {
        var file = Touch("One.Last.Shot.2026.mp4", "v");
        ReviewQueueStore.Save(new[] { E(file) }, 1);
        var back = Assert.Single(ReviewQueueStore.Load());
        Assert.Equal(file, back.FilePath);
        Assert.Equal(2, back.Candidates.Count);
        Assert.Equal("1826133", back.SelectedId);
        Assert.Equal("1607127", back.Candidates[0].TmdbId);
    }

    [Fact]
    public void ReviewQueue_DropsMissingAndOldFiles()
    {
        var kept = Touch("kept.mp4", "v");
        var old  = Touch("old.mp4", "v");
        ReviewQueueStore.Save(new[] { E(kept), E(Path.Combine(_dir, "gone.mp4")), E(old, DateTime.Now.AddDays(-90)) }, 1);
        var back = Assert.Single(ReviewQueueStore.Load());
        Assert.Equal(kept, back.FilePath);
    }

    [Fact]
    public void ReviewQueue_OlderSave_DoesNotOverwriteNewer()
    {
        var a = Touch("a.mp4", "v");
        var b = Touch("b.mp4", "v");
        ReviewQueueStore.Save(new[] { E(a), E(b) }, 2);
        ReviewQueueStore.Save(new[] { E(a) }, 1);        // arrived late
        Assert.Equal(2, ReviewQueueStore.Load().Count);
        ReviewQueueStore.Save(Array.Empty<ReviewQueueStore.Entry>(), 3);
        Assert.False(File.Exists(ReviewQueueStore.FilePath));   // empty queue → no file
        Assert.Empty(ReviewQueueStore.Load());
    }

    [Fact]
    public void ReviewQueue_DamagedFile_StartsEmpty()
    {
        File.WriteAllText(ReviewQueueStore.FilePath, "{ not json");
        Assert.Empty(ReviewQueueStore.Load());
    }

    // ── Background log writer ─────────────────────────────────────────────────

    [Fact]
    public void Log_LinesFromManyThreads_AllReachTheFile_InOrder()
    {
        var marker = "bg185-" + Guid.NewGuid().ToString("N")[..6];
        Parallel.For(0, 200, i => LogService.Info("Test", $"{marker} line {i}"));
        LogService.Flush();

        string text;
        using (var fs = new FileStream(LogService.CurrentFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        using (var sr = new StreamReader(fs)) text = sr.ReadToEnd();
        var lines = text.Split('\n').Where(l => l.Contains(marker)).ToList();
        Assert.Equal(200, lines.Count);

        // The file keeps the log's order (by sequence number).
        var seqOrder = LogService.Snapshot().Where(e => e.Message.Contains(marker)).Select(e => e.Message).ToList();
        Assert.Equal(seqOrder, lines.Select(l => l.Substring(l.IndexOf(marker, StringComparison.Ordinal)).TrimEnd('\r')).ToList());
    }

    [Fact]
    public void Log_Errors_AreWrittenStraightAway()
    {
        var marker = "err185-" + Guid.NewGuid().ToString("N")[..6];
        LogService.Error("Test", marker);
        // No Flush(): errors go to the file immediately.
        string text;
        using (var fs = new FileStream(LogService.CurrentFilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        using (var sr = new StreamReader(fs)) text = sr.ReadToEnd();
        Assert.Contains(marker, text);
    }
}
