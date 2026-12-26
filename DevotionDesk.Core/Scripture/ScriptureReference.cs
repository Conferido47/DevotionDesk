namespace DevotionDesk.Core.Scripture;

public sealed class ScriptureReference : IEquatable<ScriptureReference>
{
    public required string Book { get; init; }
    public required int Chapter { get; init; }
    public int VerseStart { get; init; } = 1;
    public int VerseEnd { get; init; } = 1;
    public bool HasVerse { get; init; } = true;
    public string MatchedText { get; init; } = string.Empty;

    public string Display
    {
        get
        {
            if (!HasVerse)
                return $"{Book} {Chapter}";

            if (VerseEnd > VerseStart)
                return $"{Book} {Chapter}:{VerseStart}-{VerseEnd}";

            return $"{Book} {Chapter}:{VerseStart}";
        }
    }

    public bool Equals(ScriptureReference? other)
    {
        if (other is null) return false;
        return string.Equals(Book, other.Book, StringComparison.OrdinalIgnoreCase)
               && Chapter == other.Chapter
               && VerseStart == other.VerseStart
               && VerseEnd == other.VerseEnd
               && HasVerse == other.HasVerse;
    }

    public override bool Equals(object? obj) => Equals(obj as ScriptureReference);

    public override int GetHashCode()
        => HashCode.Combine(Book.ToLowerInvariant(), Chapter, VerseStart, VerseEnd, HasVerse);
}
