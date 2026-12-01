using System.IO;

namespace VideoMetadataEditor.Services;

/// <summary>
/// The one place that says which video files VME handles (build 183). Before this there
/// were seven hand-copied lists, and they had drifted apart.
/// </summary>
public static class MediaFormats
{
    /// <summary>Files VME can write tags into: Files panel, watch folder, drag-drop, recovery.</summary>
    public static readonly IReadOnlySet<string> Editable = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        { ".mp4", ".mkv", ".mov", ".wmv", ".m4v", ".webm" };

    /// <summary>Files the Library and Duplicates list: everything editable, plus AVI (read-only).</summary>
    public static readonly IReadOnlySet<string> Library = new HashSet<string>(Editable, StringComparer.OrdinalIgnoreCase)
        { ".avi" };

    /// <summary>Every video container Media Health checks, tag support or not.</summary>
    public static readonly IReadOnlySet<string> AnyVideo = new HashSet<string>(Library, StringComparer.OrdinalIgnoreCase)
        { ".ts", ".m2ts", ".mts", ".mpg", ".mpeg", ".flv", ".vob", ".asf", ".qt", ".mka" };

    public static bool IsEditable(string path) => Editable.Contains(Path.GetExtension(path));
    public static bool IsLibraryFile(string path) => Library.Contains(Path.GetExtension(path));
}
