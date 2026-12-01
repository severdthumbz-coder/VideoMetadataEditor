using System;
using VideoMetadataEditor.Services;
using Xunit;

namespace VideoMetadataEditor.Tests;

/// <summary>Build 183: one shared list of video formats, and disk space set aside across parallel embeds.</summary>
public class Build183Tests
{
    [Theory]
    [InlineData(@"C:\v\a.mp4", true)]
    [InlineData(@"C:\v\a.MKV", true)]
    [InlineData(@"C:\v\a.webm", true)]
    [InlineData(@"C:\v\a.avi", false)]
    [InlineData(@"C:\v\a.ts", false)]
    [InlineData(@"C:\v\a.srt", false)]
    public void Editable_IsTheSameSixAsBefore(string path, bool expected)
    {
        Assert.Equal(expected, MediaFormats.IsEditable(path));
        Assert.Equal(expected, MetadataService.IsSupported(path));
    }

    [Fact]
    public void Lists_Nest_Editable_Library_AnyVideo()
    {
        Assert.Equal(6, MediaFormats.Editable.Count);
        Assert.True(MediaFormats.Library.IsSupersetOf(MediaFormats.Editable));
        Assert.Contains(".avi", MediaFormats.Library);
        Assert.Equal(7, MediaFormats.Library.Count);
        Assert.True(MediaFormats.AnyVideo.IsSupersetOf(MediaFormats.Library));
        Assert.Contains(".m2ts", MediaFormats.AnyVideo);
    }

    private const long GB = 1L << 30;

    [Fact]
    public void Reservation_CountsOtherEmbedsOnTheSameDrive()
    {
        var root = "T183A:\\";
        using var first = DiskSpaceReservation.TryReserve(root, 6 * GB, () => 10 * GB, out _, out var held1);
        Assert.NotNull(first);
        Assert.Equal(0L, held1);

        // 10 GB free, but 6 GB is already promised: another 6 GB file doesn't fit.
        var second = DiskSpaceReservation.TryReserve(root, 6 * GB, () => 10 * GB, out _, out var held2);
        Assert.Null(second);
        Assert.Equal(6 * GB, held2);

        // A different drive isn't affected.
        using var other = DiskSpaceReservation.TryReserve("T183B:\\", 6 * GB, () => 10 * GB, out _, out _);
        Assert.NotNull(other);
    }

    [Fact]
    public void Reservation_IsReleasedOnce_EvenIfDisposedTwice()
    {
        var root = "T183C:\\";
        var a = DiskSpaceReservation.TryReserve(root, 2 * GB, () => 10 * GB, out _, out _)!;
        var b = DiskSpaceReservation.TryReserve(root, 3 * GB, () => 10 * GB, out _, out _)!;
        Assert.Equal(5 * GB, DiskSpaceReservation.HeldOn(root));
        a.Dispose(); a.Dispose();
        Assert.Equal(3 * GB, DiskSpaceReservation.HeldOn(root));
        b.Dispose();
        Assert.Equal(0L, DiskSpaceReservation.HeldOn(root));
    }
}
