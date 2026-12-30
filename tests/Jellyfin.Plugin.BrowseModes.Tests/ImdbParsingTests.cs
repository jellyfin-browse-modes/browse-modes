using Xunit;

namespace Jellyfin.Plugin.BrowseModes.Tests;

public class ImdbParsingTests
{
    [Theory]
    [InlineData("National Lampoon&apos;s Christmas Vacation", "National Lampoon's Christmas Vacation")]
    [InlineData("Law &amp; Order", "Law & Order")]
    [InlineData("Am&#233;lie", "Amélie")]
    [InlineData("Fast & Furious", "Fast & Furious")]
    public void ParseImdb_DecodesHtmlEntitiesInTitles(string raw, string expected)
    {
        var json = "[{\"name\":\"" + raw + "\"}]";

        var item = Assert.Single(SnapshotListFetcher.ParseImdb(json, isSeries: false).Items);

        Assert.Equal(expected, item.Title);
    }
}
