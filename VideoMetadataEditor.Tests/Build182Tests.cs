using System;
using System.IO;
using VideoMetadataEditor.Services;
using Xunit;

namespace VideoMetadataEditor.Tests;

/// <summary>Build 182: downloaded subtitle file names are checked and stay in the video's folder.</summary>
public class Build182Tests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "vme182_" + Guid.NewGuid().ToString("N"));
    public Build182Tests() => Directory.CreateDirectory(_dir);
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    [Theory]
    [InlineData("en",    "srt",  false, false, "Movie.en.srt")]
    [InlineData("pt-BR", "srt",  false, false, "Movie.pt-BR.srt")]
    [InlineData("zh-CN", ".ass", true,  true,  "Movie.zh-CN.forced.hi.ass")]
    [InlineData("",      "vtt",  false, false, "Movie.vtt")]
    [InlineData(null,    null,   false, false, "Movie.srt")]
    public void NormalNames_AreUnchanged(string? lang, string? fmt, bool forced, bool hi, string expected) =>
        Assert.Equal(expected, OpenSubtitlesService.BuildSubtitleFileName("Movie", lang, fmt, forced, hi));

    [Theory]
    [InlineData(@"..\..\evil", "srt")]
    [InlineData("../x",        "srt")]
    [InlineData("en",          @"exe\..\..\x")]
    [InlineData("e:n",         "s?t")]
    public void BadValues_CantLeaveTheFolder(string lang, string fmt)
    {
        var path = OpenSubtitlesService.ResolveSubtitlePath(_dir, "Movie", lang, fmt, false, false);
        Assert.Equal(Path.GetFullPath(_dir), Path.GetDirectoryName(path));
        Assert.StartsWith("Movie", Path.GetFileName(path));
        Assert.DoesNotContain("..", Path.GetFileName(path));
    }

    [Fact]
    public void ExistingFile_GetsNumberedCopy_EvenWithDottedFormat()   // used to loop forever
    {
        File.WriteAllText(Path.Combine(_dir, "Movie.en.srt"), "");
        File.WriteAllText(Path.Combine(_dir, "Movie.en_1.srt"), "");
        var path = OpenSubtitlesService.ResolveSubtitlePath(_dir, "Movie", "en", ".srt", false, false);
        Assert.Equal("Movie.en_2.srt", Path.GetFileName(path));
    }
}
