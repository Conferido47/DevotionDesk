using DevotionDesk.Core.Pdf;

namespace DevotionDesk.Tests;

public class DateHeadingDetectorTests
{
    private static readonly DateTime Christmas = new(2026, 12, 25);

    [Theory]
    [InlineData("December 25")]
    [InlineData("December 25th")]
    [InlineData("Dec. 25")]
    [InlineData("Dec 25")]
    [InlineData("25 December")]
    [InlineData("Morning reading for DECEMBER 25")]
    public void PageContainsDateHeading_RecognizesCommonHeadings(string text)
    {
        Assert.True(DateHeadingDetector.PageContainsDateHeading(text, Christmas));
    }

    [Fact]
    public void PageContainsDateHeading_RejectsUnrelatedPages()
    {
        Assert.False(DateHeadingDetector.PageContainsDateHeading("Chapter 3: The Title Page", Christmas));
        Assert.False(DateHeadingDetector.PageContainsDateHeading("December 24 evening", Christmas));
    }

    [Fact]
    public void FindFirstPage_ReturnsOneBasedIndex()
    {
        var pages = new[]
        {
            "Cover",
            "Preface",
            "Dec. 25 — A Thrilling Message"
        };

        Assert.Equal(3, DateHeadingDetector.FindFirstPage(pages, Christmas));
    }

    [Fact]
    public void FindFirstPage_ReturnsNullWhenMissing()
    {
        Assert.Null(DateHeadingDetector.FindFirstPage(new[] { "No dates here" }, Christmas));
    }
}
