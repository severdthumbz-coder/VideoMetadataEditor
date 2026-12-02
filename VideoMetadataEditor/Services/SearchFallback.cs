using System.Text.RegularExpressions;

namespace VideoMetadataEditor.Services;

/// <summary>
/// Other ways to ask TMDB for a movie when a search finds nothing (build 186).
/// "The 'Burbs 1989" found nothing on TMDB, so the only results were OMDb's, and the
/// first of those was a different title. The film is on TMDB as "The 'Burbs" (1989);
/// the leading apostrophe and the year in the text are what trip the search up.
/// Only used after a search returns no results, so searches that work are unchanged.
/// WPF-free so it's unit-tested.
/// </summary>
public static class SearchFallback
{
    // "Title 1989" or "Title (1989)" — a year at the end, after a space.
    private static readonly Regex TrailingYear = new(@"^(?<t>.+?)\s+\(?(?<y>(?:19|20)\d{2})\)?$", RegexOptions.Compiled);
    private static readonly Regex Apostrophes  = new("['‘’`]", RegexOptions.Compiled);
    private static readonly Regex Spaces       = new(@"\s{2,}", RegexOptions.Compiled);

    public static string WithoutApostrophes(string s) => Spaces.Replace(Apostrophes.Replace(s, ""), " ").Trim();

    /// <summary>
    /// The searches to try, in order, after (<paramref name="query"/>, <paramref name="year"/>)
    /// found nothing: without apostrophes; the year moved from the text to the year
    /// filter; then without the year at all. Never repeats the original or itself.
    /// </summary>
    public static IReadOnlyList<(string query, string? year)> Alternatives(string query, string? year)
    {
        var q = (query ?? string.Empty).Trim();
        var y = string.IsNullOrWhiteSpace(year) ? null : year.Trim();
        var m = TrailingYear.Match(q);
        var title    = m.Success ? m.Groups["t"].Value.Trim() : q;
        var textYear = m.Success ? m.Groups["y"].Value : null;
        var filter   = y ?? textYear;

        var list = new List<(string, string?)>();
        void Add(string text, string? yr)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            if (string.Equals(text, q, StringComparison.OrdinalIgnoreCase) && yr == y) return;
            if (list.Any(x => string.Equals(x.Item1, text, StringComparison.OrdinalIgnoreCase) && x.Item2 == yr)) return;
            list.Add((text, yr));
        }

        Add(WithoutApostrophes(q), y);
        if (filter != null)
        {
            Add(title, filter);
            Add(WithoutApostrophes(title), filter);
        }
        Add(title, null);
        Add(WithoutApostrophes(title), null);
        return list;
    }
}
