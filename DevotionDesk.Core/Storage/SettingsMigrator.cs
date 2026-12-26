using System.Text.Json;

namespace DevotionDesk.Core.Storage;

public static class SettingsMigrator
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public static AppSettings LoadSettings(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new AppSettings();

        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            Normalize(settings);
            return settings;
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static string SaveSettings(AppSettings settings)
    {
        Normalize(settings);
        return JsonSerializer.Serialize(settings, JsonOptions);
    }

    public static Dictionary<string, PdfReaderState> LoadPdfReaderState(string? json)
    {
        var result = new Dictionary<string, PdfReaderState>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(json))
            return result;

        try
        {
            var dict = JsonSerializer.Deserialize<Dictionary<string, PdfReaderState>>(json, JsonOptions);
            if (dict == null)
                return result;

            foreach (var kv in dict)
            {
                if (string.IsNullOrWhiteSpace(kv.Key) || kv.Value == null)
                    continue;

                if (kv.Value.Page < 1)
                    kv.Value.Page = 1;
                if (kv.Value.Scale <= 0)
                    kv.Value.Scale = 1.0;

                result[kv.Key] = kv.Value;
            }
        }
        catch
        {
            result.Clear();
        }

        return result;
    }

    public static string SavePdfReaderState(Dictionary<string, PdfReaderState> states)
        => JsonSerializer.Serialize(states, JsonOptions);

    public static void Normalize(AppSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.Theme))
            settings.Theme = "Light";

        var theme = settings.Theme.Trim();
        if (theme.Equals("dark", StringComparison.OrdinalIgnoreCase))
            settings.Theme = "Dark";
        else if (theme.Equals("sepia", StringComparison.OrdinalIgnoreCase) ||
                 theme.Equals("paper", StringComparison.OrdinalIgnoreCase))
            settings.Theme = "Sepia";
        else
            settings.Theme = "Light";

        if (string.IsNullOrWhiteSpace(settings.BibleTranslation))
            settings.BibleTranslation = "kjv";

        if (string.IsNullOrWhiteSpace(settings.BibleCompareTranslation))
            settings.BibleCompareTranslation = "web";

        if (settings.BibleFontSize < 12)
            settings.BibleFontSize = 12;
        if (settings.BibleFontSize > 28)
            settings.BibleFontSize = 28;

        if (settings.LastBibleChapter < 1)
            settings.LastBibleChapter = 1;
        if (settings.LastBibleVerseStart < 1)
            settings.LastBibleVerseStart = 1;
        if (settings.LastBibleVerseEnd < settings.LastBibleVerseStart)
            settings.LastBibleVerseEnd = settings.LastBibleVerseStart;

        if (settings.SidebarWidth < 180)
            settings.SidebarWidth = 260;
        if (settings.BiblePaneWidth < 280)
            settings.BiblePaneWidth = 380;
    }
}
