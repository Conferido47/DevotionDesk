using DevotionDesk.Core.Scripture;

namespace DevotionDesk.Tests;

public class QuickJumpParserTests
{
    [Theory]
    [InlineData("rom 8:28", "Romans", 8, 28, 28)]
    [InlineData("gen 1:1-5", "Genesis", 1, 1, 5)]
    [InlineData("Ps 23:1", "Psalms", 23, 1, 1)]
    [InlineData("1 cor 13:4-7", "1 Corinthians", 13, 4, 7)]
    [InlineData("jn 3:16", "John", 3, 16, 16)]
    public void TryParse_AcceptsQuickJumpQueries(string query, string book, int chapter, int start, int end)
    {
        Assert.True(QuickJumpParser.TryParse(query, out var reference));
        Assert.Equal(book, reference.Book);
        Assert.Equal(chapter, reference.Chapter);
        Assert.Equal(start, reference.VerseStart);
        Assert.Equal(end, reference.VerseEnd);
    }

    [Fact]
    public void TryParse_RejectsEmptyAndUnknownQueries()
    {
        Assert.False(QuickJumpParser.TryParse("", out _));
        Assert.False(QuickJumpParser.TryParse("hello world", out _));
        Assert.False(QuickJumpParser.TryParse("page 12", out _));
    }
}
