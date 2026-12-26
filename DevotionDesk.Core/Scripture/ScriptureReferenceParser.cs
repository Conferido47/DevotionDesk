using System.Text;
using System.Text.RegularExpressions;

namespace DevotionDesk.Core.Scripture;

public static class ScriptureReferenceParser
{
    private static readonly Regex ReferenceRegex = BuildRegex();

    public static IReadOnlyList<ScriptureReference> FindAll(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Array.Empty<ScriptureReference>();

        var normalized = NormalizeText(text);
        var results = new List<ScriptureReference>();
        var seen = new HashSet<ScriptureReference>();

        foreach (Match match in ReferenceRegex.Matches(normalized))
        {
            if (!TryFromMatch(match, out var reference))
                continue;

            if (seen.Add(reference))
                results.Add(reference);
        }

        return results;
    }

    public static bool TryParse(string? text, out ScriptureReference reference)
    {
        reference = null!;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var normalized = NormalizeText(text).Trim();
        var match = ReferenceRegex.Match(normalized);
        if (!match.Success || match.Index != 0)
            return false;

        // Allow trailing punctuation from a typed query.
        var trailing = normalized[match.Length..].Trim().Trim('.', ',', ';');
        if (trailing.Length > 0)
            return false;

        return TryFromMatch(match, out reference);
    }

    internal static string NormalizeText(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            sb.Append(ch switch
            {
                '\u2010' or '\u2011' or '\u2012' or '\u2013' or '\u2014' or '\u2015' or '\u2212' => '-',
                '\u00A0' => ' ',
                _ => ch
            });
        }

        return sb.ToString();
    }

    private static bool TryFromMatch(Match match, out ScriptureReference reference)
    {
        reference = null!;
        var bookRaw = match.Groups["book"].Value;
        if (!BibleCanon.TryResolveBook(bookRaw, out var book))
            return false;

        if (!int.TryParse(match.Groups["chapter"].Value, out var chapter))
            return false;

        if (!BibleCanon.IsValidChapter(book, chapter))
            return false;

        var hasVerse = match.Groups["vs"].Success;
        var verseStart = 1;
        var verseEnd = 1;

        if (hasVerse)
        {
            if (!int.TryParse(match.Groups["vs"].Value, out verseStart) || verseStart < 1)
                return false;

            verseEnd = verseStart;
            if (match.Groups["ve"].Success)
            {
                if (!int.TryParse(match.Groups["ve"].Value, out verseEnd) || verseEnd < 1)
                    return false;

                // Cross-chapter ranges such as John 3:16-4:2 stay on the starting chapter
                // and keep the starting verse through the cited end verse number when possible.
                if (match.Groups["ce"].Success &&
                    int.TryParse(match.Groups["ce"].Value, out var endChapter) &&
                    endChapter != chapter)
                {
                    verseEnd = verseStart;
                }
                else if (verseEnd < verseStart)
                {
                    (verseStart, verseEnd) = (verseEnd, verseStart);
                }
            }
        }

        reference = new ScriptureReference
        {
            Book = book,
            Chapter = chapter,
            VerseStart = verseStart,
            VerseEnd = verseEnd,
            HasVerse = hasVerse,
            MatchedText = match.Value.Trim()
        };
        return true;
    }

    private static Regex BuildRegex()
    {
        var aliases = BibleCanon.AliasesLongestFirst
            .Select(ToAliasPattern)
            .Where(p => p.Length > 0)
            .Distinct()
            .ToList();

        var bookAlt = string.Join("|", aliases);
        var pattern =
            $@"(?<![A-Za-z0-9])(?<book>{bookAlt})\.?\s*(?<chapter>\d{{1,3}})(?:\s*:\s*(?<vs>\d{{1,3}})(?:\s*-\s*(?:(?<ce>\d{{1,3}})\s*:\s*)?(?<ve>\d{{1,3}}))?)?(?![A-Za-z0-9])";

        return new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    }

    private static string ToAliasPattern(string alias)
    {
        var parts = alias.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
            return string.Empty;

        // Allow optional periods and flexible spacing: "1 Cor." / "1Cor" / "Ps."
        var escaped = parts.Select(Regex.Escape);
        return string.Join(@"\.?\s*", escaped);
    }
}
