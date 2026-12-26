using System.Text.RegularExpressions;

namespace DevotionDesk.Core.Scripture;

public static class BibleCanon
{
    public static readonly string[] BookOrder =
    {
        "Genesis", "Exodus", "Leviticus", "Numbers", "Deuteronomy",
        "Joshua", "Judges", "Ruth", "1 Samuel", "2 Samuel", "1 Kings", "2 Kings",
        "1 Chronicles", "2 Chronicles", "Ezra", "Nehemiah", "Esther", "Job",
        "Psalms", "Proverbs", "Ecclesiastes", "Song of Solomon", "Isaiah", "Jeremiah",
        "Lamentations", "Ezekiel", "Daniel", "Hosea", "Joel", "Amos", "Obadiah",
        "Jonah", "Micah", "Nahum", "Habakkuk", "Zephaniah", "Haggai", "Zechariah",
        "Malachi",
        "Matthew", "Mark", "Luke", "John", "Acts", "Romans",
        "1 Corinthians", "2 Corinthians", "Galatians", "Ephesians", "Philippians",
        "Colossians", "1 Thessalonians", "2 Thessalonians", "1 Timothy", "2 Timothy",
        "Titus", "Philemon", "Hebrews", "James", "1 Peter", "2 Peter", "1 John",
        "2 John", "3 John", "Jude", "Revelation"
    };

    public static readonly IReadOnlyDictionary<string, int> ChapterCounts =
        new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["Genesis"] = 50, ["Exodus"] = 40, ["Leviticus"] = 27, ["Numbers"] = 36, ["Deuteronomy"] = 34,
            ["Joshua"] = 24, ["Judges"] = 21, ["Ruth"] = 4, ["1 Samuel"] = 31, ["2 Samuel"] = 24,
            ["1 Kings"] = 22, ["2 Kings"] = 25, ["1 Chronicles"] = 29, ["2 Chronicles"] = 36,
            ["Ezra"] = 10, ["Nehemiah"] = 13, ["Esther"] = 10, ["Job"] = 42, ["Psalms"] = 150,
            ["Proverbs"] = 31, ["Ecclesiastes"] = 12, ["Song of Solomon"] = 8, ["Isaiah"] = 66,
            ["Jeremiah"] = 52, ["Lamentations"] = 5, ["Ezekiel"] = 48, ["Daniel"] = 12, ["Hosea"] = 14,
            ["Joel"] = 3, ["Amos"] = 9, ["Obadiah"] = 1, ["Jonah"] = 4, ["Micah"] = 7, ["Nahum"] = 3,
            ["Habakkuk"] = 3, ["Zephaniah"] = 3, ["Haggai"] = 2, ["Zechariah"] = 14, ["Malachi"] = 4,
            ["Matthew"] = 28, ["Mark"] = 16, ["Luke"] = 24, ["John"] = 21, ["Acts"] = 28, ["Romans"] = 16,
            ["1 Corinthians"] = 16, ["2 Corinthians"] = 13, ["Galatians"] = 6, ["Ephesians"] = 6,
            ["Philippians"] = 4, ["Colossians"] = 4, ["1 Thessalonians"] = 5, ["2 Thessalonians"] = 3,
            ["1 Timothy"] = 6, ["2 Timothy"] = 4, ["Titus"] = 3, ["Philemon"] = 1, ["Hebrews"] = 13,
            ["James"] = 5, ["1 Peter"] = 5, ["2 Peter"] = 3, ["1 John"] = 5, ["2 John"] = 1,
            ["3 John"] = 1, ["Jude"] = 1, ["Revelation"] = 22
        };

    private static readonly Dictionary<string, string> AliasToBook = BuildAliasMap();

    public static IReadOnlyList<string> AliasesLongestFirst { get; } =
        AliasToBook.Keys.OrderByDescending(a => a.Length).ThenBy(a => a, StringComparer.OrdinalIgnoreCase).ToList();

    public static bool TryResolveBook(string? raw, out string book)
    {
        book = string.Empty;
        if (string.IsNullOrWhiteSpace(raw))
            return false;

        var key = NormalizeAlias(raw);
        if (AliasToBook.TryGetValue(key, out var resolved))
        {
            book = resolved;
            return true;
        }

        return false;
    }

    public static bool IsValidChapter(string book, int chapter)
        => ChapterCounts.TryGetValue(book, out var count) && chapter >= 1 && chapter <= count;

    public static string NormalizeAlias(string raw)
    {
        var s = raw.Trim().ToLowerInvariant();
        s = s.Replace(".", " ");
        s = Regex.Replace(s, @"\s+", " ").Trim();
        s = s.Replace("first ", "1 ").Replace("second ", "2 ").Replace("third ", "3 ");
        s = s.Replace("i ", "1 ").Replace("ii ", "2 ").Replace("iii ", "3 ");
        if (s.StartsWith("i ", StringComparison.Ordinal))
            s = "1 " + s[2..];
        return s;
    }

    private static Dictionary<string, string> BuildAliasMap()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        void Add(string book, params string[] aliases)
        {
            map[NormalizeAlias(book)] = book;
            foreach (var alias in aliases)
                map[NormalizeAlias(alias)] = book;
        }

        Add("Genesis", "gen", "ge", "gn");
        Add("Exodus", "exo", "ex", "exod");
        Add("Leviticus", "lev", "le", "lv");
        Add("Numbers", "num", "nu", "nm", "nb");
        Add("Deuteronomy", "deut", "deu", "dt");
        Add("Joshua", "josh", "jos", "jsh");
        Add("Judges", "judg", "jdg", "jg", "jdgs");
        Add("Ruth", "rth", "ru");
        Add("1 Samuel", "1 sam", "1sam", "1 sa", "1sa", "i samuel", "i sam", "1st samuel");
        Add("2 Samuel", "2 sam", "2sam", "2 sa", "2sa", "ii samuel", "ii sam", "2nd samuel");
        Add("1 Kings", "1 kgs", "1kgs", "1 ki", "1ki", "1 kin", "i kings", "i kgs");
        Add("2 Kings", "2 kgs", "2kgs", "2 ki", "2ki", "2 kin", "ii kings", "ii kgs");
        Add("1 Chronicles", "1 chr", "1chr", "1 chron", "1 ch", "i chronicles", "i chr");
        Add("2 Chronicles", "2 chr", "2chr", "2 chron", "2 ch", "ii chronicles", "ii chr");
        Add("Ezra", "ezr");
        Add("Nehemiah", "neh", "ne");
        Add("Esther", "est", "esth", "es");
        Add("Job", "jb");
        Add("Psalms", "psalm", "ps", "psa", "psm", "pss");
        Add("Proverbs", "prov", "pro", "prv", "pr");
        Add("Ecclesiastes", "eccl", "ecc", "ec", "qoh");
        Add("Song of Solomon", "song of songs", "song", "sos", "so", "canticles", "canticle", "cant");
        Add("Isaiah", "isa", "is");
        Add("Jeremiah", "jer", "je", "jr");
        Add("Lamentations", "lam", "la");
        Add("Ezekiel", "ezek", "eze", "ezk");
        Add("Daniel", "dan", "da", "dn");
        Add("Hosea", "hos", "ho");
        Add("Joel", "jl");
        Add("Amos", "amo", "am");
        Add("Obadiah", "obad", "oba", "ob");
        Add("Jonah", "jon", "jnh");
        Add("Micah", "mic", "mc");
        Add("Nahum", "nah", "na");
        Add("Habakkuk", "hab", "hb");
        Add("Zephaniah", "zeph", "zep", "zp");
        Add("Haggai", "hag", "hg");
        Add("Zechariah", "zech", "zec", "zc");
        Add("Malachi", "mal", "ml");
        Add("Matthew", "matt", "mat", "mt");
        Add("Mark", "mrk", "mar", "mk", "mr");
        Add("Luke", "luk", "lk");
        Add("John", "joh", "jhn", "jn");
        Add("Acts", "act", "ac");
        Add("Romans", "rom", "ro", "rm");
        Add("1 Corinthians", "1 cor", "1cor", "1 co", "1co", "i corinthians", "i cor", "1st corinthians");
        Add("2 Corinthians", "2 cor", "2cor", "2 co", "2co", "ii corinthians", "ii cor", "2nd corinthians");
        Add("Galatians", "gal", "ga");
        Add("Ephesians", "eph", "ephes");
        Add("Philippians", "phil", "php", "pp");
        Add("Colossians", "col", "co");
        Add("1 Thessalonians", "1 thess", "1thess", "1 th", "1th", "1 thes", "i thessalonians", "i thess");
        Add("2 Thessalonians", "2 thess", "2thess", "2 th", "2th", "2 thes", "ii thessalonians", "ii thess");
        Add("1 Timothy", "1 tim", "1tim", "1 ti", "1ti", "i timothy", "i tim");
        Add("2 Timothy", "2 tim", "2tim", "2 ti", "2ti", "ii timothy", "ii tim");
        Add("Titus", "tit", "ti");
        Add("Philemon", "philem", "phm", "pm");
        Add("Hebrews", "heb", "hb");
        Add("James", "jas", "jam", "jm");
        Add("1 Peter", "1 pet", "1pet", "1 pe", "1pe", "1 pt", "i peter", "i pet");
        Add("2 Peter", "2 pet", "2pet", "2 pe", "2pe", "2 pt", "ii peter", "ii pet");
        Add("1 John", "1 jn", "1jn", "1 joh", "1jo", "1 jhn", "i john", "i jn");
        Add("2 John", "2 jn", "2jn", "2 joh", "2jo", "2 jhn", "ii john", "ii jn");
        Add("3 John", "3 jn", "3jn", "3 joh", "3jo", "3 jhn", "iii john", "iii jn");
        Add("Jude", "jud", "jde");
        Add("Revelation", "rev", "re", "rv", "apocalypse");

        // Hebrews alias "hb" collides with Habakkuk "hb". Prefer Hebrews for "heb"/"hb" is messy.
        // Keep Habakkuk as hab/hb and Hebrews as heb only.
        map[NormalizeAlias("hb")] = "Habakkuk";
        map[NormalizeAlias("heb")] = "Hebrews";

        return map;
    }
}
