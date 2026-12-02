using System.Linq;
using VideoMetadataEditor.Services;
using Xunit;

namespace VideoMetadataEditor.Tests;

/// <summary>Build 186: when a TMDB movie search finds nothing, other forms of the query are tried.</summary>
public class Build186Tests
{
    [Fact]
    public void Burbs_TriesWithoutApostrophe_ThenYearAsFilter()
    {
        var alts = SearchFallback.Alternatives("The 'Burbs 1989", null);
        Assert.Equal(("The Burbs 1989", (string?)null), alts[0]);
        Assert.Contains(("The 'Burbs", "1989"), alts);
        Assert.Contains(("The Burbs", "1989"), alts);
        Assert.Contains(("The 'Burbs", (string?)null), alts);
        // Year-filtered forms come before the any-year forms.
        var order = alts.ToList();
        Assert.True(order.IndexOf(("The 'Burbs", "1989")) < order.IndexOf(("The 'Burbs", (string?)null)));
    }

    [Fact]
    public void YearFilterGiven_IsKept_AndTextYearStripped()
    {
        var alts = SearchFallback.Alternatives("The 'Burbs 1989", "1989");
        Assert.Equal(("The Burbs 1989", "1989"), alts[0]);
        Assert.Contains(("The 'Burbs", "1989"), alts);
    }

    [Fact]
    public void ParenthesisedYear_IsRecognised() =>
        Assert.Contains(("Heat", "1995"), SearchFallback.Alternatives("Heat (1995)", null));

    [Theory]
    [InlineData("1917")]                   // the title is a year
    [InlineData("2001 A Space Odyssey")]   // year-like number at the start
    public void YearShapedTitles_AreNotCut(string title)
    {
        var alts = SearchFallback.Alternatives(title, null);
        Assert.DoesNotContain(alts, a => a.query.Length < title.Length && a.year != null);
    }

    [Fact]
    public void NeverRepeatsTheOriginal_OrItself()
    {
        var alts = SearchFallback.Alternatives("Heat", null);
        Assert.Empty(alts);   // nothing else to try
        var b = SearchFallback.Alternatives("Marvel's Avengers 2012", null);
        Assert.Equal(b.Count, b.Distinct().Count());
        Assert.DoesNotContain(("Marvel's Avengers 2012", (string?)null), b);
    }

    [Fact]
    public void CurlyApostrophes_AreRemovedToo() =>
        Assert.Equal("Schindlers List", SearchFallback.WithoutApostrophes("Schindler’s  List"));
}
