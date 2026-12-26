namespace DevotionDesk.Core.Scripture;

public static class QuickJumpParser
{
    public static bool TryParse(string? query, out ScriptureReference reference)
    {
        reference = null!;
        if (string.IsNullOrWhiteSpace(query))
            return false;

        var trimmed = query.Trim();
        if (ScriptureReferenceParser.TryParse(trimmed, out reference))
            return true;

        // Accept "rom 8 28" and "gen 1 1-5" as typed shortcuts.
        var relaxed = trimmed.Replace(' ', ':');
        // Only rewrite the first chapter/verse gap: keep book spaces intact by parsing tokens.
        var tokens = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length >= 2)
        {
            // Find the first token that starts with a digit after the book portion.
            var chapterIndex = -1;
            for (var i = 1; i < tokens.Length; i++)
            {
                if (char.IsDigit(tokens[i][0]))
                {
                    chapterIndex = i;
                    break;
                }
            }

            if (chapterIndex > 0)
            {
                var book = string.Join(" ", tokens.Take(chapterIndex));
                var rest = string.Join(" ", tokens.Skip(chapterIndex));
                rest = rest.Replace(' ', ':');
                var candidate = $"{book} {rest}";
                if (ScriptureReferenceParser.TryParse(candidate, out reference))
                    return true;
            }
        }

        return ScriptureReferenceParser.TryParse(relaxed, out reference);
    }
}
