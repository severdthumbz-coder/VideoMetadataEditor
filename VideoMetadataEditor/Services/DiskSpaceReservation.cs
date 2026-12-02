using System.IO;

namespace VideoMetadataEditor.Services;

/// <summary>
/// Sets aside disk space for embeds that are copying a file to a temp file (build 183).
/// Each embed used to check free space only for itself, so with several running at once
/// they could all pass the check and still fill the drive together.
/// </summary>
public static class DiskSpaceReservation
{
    private static readonly Dictionary<string, long> _held = new(StringComparer.OrdinalIgnoreCase);
    private static readonly object _lock = new();

    /// <summary>
    /// Free bytes on the drive or network share holding <paramref name="path"/> (a folder or
    /// a file in it). Build 187: <c>DriveInfo</c> only takes drive letters, so for a file on
    /// \\server\share it threw, and every embed there skipped the safe temp-copy write.
    /// Returns null when it can't be told.
    /// </summary>
    public static long? FreeBytes(string path)
    {
        try
        {
            var full = Path.GetFullPath(path);
            var root = Path.GetPathRoot(full) ?? full;
            if (!root.StartsWith(@"\\", StringComparison.Ordinal))
                return new DriveInfo(root).AvailableFreeSpace;

            if (!OperatingSystem.IsWindows()) return null;
            var dir = Directory.Exists(full) ? full : Path.GetDirectoryName(full) ?? root;
            if (!dir.EndsWith('\\')) dir += '\\';
            return GetDiskFreeSpaceEx(dir, out var available, out _, out _) ? (long)available : null;
        }
        catch { return null; }
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode,
        SetLastError = true, EntryPoint = "GetDiskFreeSpaceExW")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool GetDiskFreeSpaceEx(string directoryName, out ulong freeBytesAvailable,
                                                  out ulong totalBytes, out ulong totalFreeBytes);

    /// <summary>Bytes currently set aside on <paramref name="root"/>.</summary>
    public static long HeldOn(string root)
    {
        lock (_lock) return _held.TryGetValue(root, out var h) ? h : 0;
    }

    /// <summary>
    /// Sets aside <paramref name="bytes"/> on the drive <paramref name="root"/> if the free
    /// space, minus what other embeds have already set aside, covers it. Returns null when
    /// it doesn't. Dispose the result once the space is really used (the copy finished) or
    /// no longer needed.
    /// </summary>
    public static IDisposable? TryReserve(string root, long bytes, Func<long> freeSpace,
                                          out long free, out long heldByOthers)
    {
        lock (_lock)
        {
            free = freeSpace();
            heldByOthers = _held.TryGetValue(root, out var h) ? h : 0;
            if (free - heldByOthers < bytes) return null;
            _held[root] = heldByOthers + bytes;
            return new Reservation(root, bytes);
        }
    }

    private sealed class Reservation(string root, long bytes) : IDisposable
    {
        private int _done;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _done, 1) == 1) return;
            lock (_lock)
            {
                var left = (_held.TryGetValue(root, out var h) ? h : 0) - bytes;
                if (left > 0) _held[root] = left; else _held.Remove(root);
            }
        }
    }
}
