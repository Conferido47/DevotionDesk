using System.Text;
using System.Text.RegularExpressions;

namespace DevotionDesk.Core.Pdf;

public static class PdfTitleFormatter
{
    private static readonly HashSet<string> LanguagePrefixes = new(StringComparer.OrdinalIgnoreCase)
    {
        "en", "eng", "english", "es", "fr", "de", "pt", "it"
    };

    public static string PreferDisplayName(string? customAlias, string? metadataTitle, string fileName)
    {
        if (!string.IsNullOrWhiteSpace(customAlias))
            return customAlias.Trim();

        if (IsUsableMetadataTitle(metadataTitle, fileName))
            return CleanTitle(metadataTitle!);

        return FromFileName(fileName);
    }

    public static string FromFileName(string fileName)
    {
        var baseName = Path.GetFileNameWithoutExtension(fileName ?? string.Empty);
        if (string.IsNullOrWhiteSpace(baseName))
            return "Untitled PDF";

        var cleaned = baseName.Replace('_', ' ').Replace('-', ' ').Replace('.', ' ');
        cleaned = Regex.Replace(cleaned, @"\s+", " ").Trim();

        var parts = cleaned.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        if (parts.Count >= 2 && LanguagePrefixes.Contains(parts[0]) && parts[0].Length <= 7)
            parts.RemoveAt(0);

        cleaned = string.Join(" ", parts);
        cleaned = InsertCamelSpaces(cleaned);
        cleaned = Regex.Replace(cleaned, @"\s+", " ").Trim();

        if (cleaned.Length == 0)
            return "Untitled PDF";

        if (cleaned.All(c => !char.IsLetter(c) || char.IsUpper(c) || !char.IsLetter(c)))
            return cleaned;

        return ToFriendlyCase(cleaned);
    }

    public static bool IsUsableMetadataTitle(string? metadataTitle, string fileName)
    {
        if (string.IsNullOrWhiteSpace(metadataTitle))
            return false;

        var title = CleanTitle(metadataTitle);
        if (title.Length < 3)
            return false;

        var fileBase = Path.GetFileNameWithoutExtension(fileName ?? string.Empty);
        if (string.Equals(title, fileBase, StringComparison.OrdinalIgnoreCase))
            return false;

        if (title.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            return false;

        return true;
    }

    public static string CleanTitle(string title)
    {
        var s = title.Replace('\r', ' ').Replace('\n', ' ').Trim();
        s = Regex.Replace(s, @"\s+", " ");
        return s;
    }

    private static string InsertCamelSpaces(string value)
    {
        var sb = new StringBuilder(value.Length + 8);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (i > 0 && char.IsUpper(c) && char.IsLower(value[i - 1]))
                sb.Append(' ');
            sb.Append(c);
        }

        return sb.ToString();
    }

    private static string ToFriendlyCase(string value)
    {
        var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < parts.Length; i++)
        {
            var p = parts[i];
            if (p.Length == 0) continue;
            var letters = p.Where(char.IsLetter).ToArray();
            if (letters.Length > 0 && letters.Count(char.IsUpper) >= 2)
                continue;
            if (letters.Length > 0 && letters.All(char.IsUpper) && p.Length <= 5)
                continue;
            parts[i] = char.ToUpperInvariant(p[0]) + (p.Length > 1 ? p[1..].ToLowerInvariant() : string.Empty);
        }

        return string.Join(" ", parts);
    }
}
