using DevotionDesk.Core.Scripture;

namespace DevotionDesk.Tests;

public class ScriptureReferenceParserTests
{
    [Theory]
    [InlineData("John 3:16", "John", 3, 16, 16)]
    [InlineData("Ps. 23:1-4", "Psalms", 23, 1, 4)]
    [InlineData("1 Cor. 13:4–7", "1 Corinthians", 13, 4, 7)]
    [InlineData("Rom. 8:28", "Romans", 8, 28, 28)]
    [InlineData("Genesis 1:1", "Genesis", 1, 1, 1)]
    [InlineData("1 John 4:8", "1 John", 4, 8, 8)]
    [InlineData("Song of Solomon 2:1", "Song of Solomon", 2, 1, 1)]
    [InlineData("Matt 5:3-12", "Matthew", 5, 3, 12)]
    public void FindAll_DetectsCommonReferences(string text, string book, int chapter, int start, int end)
    {
        var found = ScriptureReferenceParser.FindAll($"Read {text} today.");
        Assert.Contains(found, r =>
            r.Book == book && r.Chapter == chapter && r.VerseStart == start && r.VerseEnd == end);
    }

    [Fact]
    public void FindAll_DeduplicatesRepeatedReferences()
    {
        var found = ScriptureReferenceParser.FindAll("John 3:16 and again John 3:16.");
        Assert.Single(found);
        Assert.Equal("John 3:16", found[0].Display);
    }

    [Fact]
    public void FindAll_IgnoresUnknownBooks()
    {
        var found = ScriptureReferenceParser.FindAll("See page 3:16 in the notes.");
        Assert.Empty(found);
    }

    [Fact]
    public void TryParse_AcceptsAbbreviatedQuery()
    {
        Assert.True(ScriptureReferenceParser.TryParse("rom 8:28", out var reference));
        Assert.Equal("Romans", reference.Book);
        Assert.Equal(8, reference.Chapter);
        Assert.Equal(28, reference.VerseStart);
    }

    [Fact]
    public void FindAll_SupportsChapterOnlyReference()
    {
        var found = ScriptureReferenceParser.FindAll("Turn to Psalm 23 for comfort.");
        Assert.Contains(found, r => r.Book == "Psalms" && r.Chapter == 23 && !r.HasVerse);
    }
}
