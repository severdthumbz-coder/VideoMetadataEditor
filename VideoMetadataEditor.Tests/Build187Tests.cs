using System.IO;
using VideoMetadataEditor.Services;
using Xunit;

namespace VideoMetadataEditor.Tests;

/// <summary>Build 187: free space is read the same way for a folder and for a file in it.</summary>
public class Build187Tests
{
    [Fact]
    public void FreeBytes_LocalFolder_IsKnown()
    {
        var free = DiskSpaceReservation.FreeBytes(Path.GetTempPath());
        Assert.NotNull(free);
        Assert.True(free > 0);
    }

    [Fact]
    public void FreeBytes_FileThatDoesNotExistYet_UsesItsDrive()
    {
        var path = Path.Combine(Path.GetTempPath(), "vme187-not-there.mp4");
        Assert.Equal(DiskSpaceReservation.FreeBytes(Path.GetTempPath()).HasValue,
                     DiskSpaceReservation.FreeBytes(path).HasValue);
    }

    [Fact]
    public void FreeBytes_Garbage_IsNull_NotAnException() =>
        Assert.Null(DiskSpaceReservation.FreeBytes("\0bad"));
}
