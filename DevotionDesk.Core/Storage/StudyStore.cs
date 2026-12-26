using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DevotionDesk.Core.Storage;

public sealed class BookmarkEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Kind { get; set; } = "pdf"; // pdf | bible
    public string Title { get; set; } = string.Empty;
    public string? PdfFileName { get; set; }
    public int Page { get; set; }
    public string? Book { get; set; }
    public int Chapter { get; set; }
    public int VerseStart { get; set; }
    public int VerseEnd { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

public sealed class StudyStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly string _rootDir;
    private readonly string _notesDir;
    private readonly string _bookmarksPath;

    public StudyStore(string appDataDir)
    {
        _rootDir = appDataDir;
        _notesDir = Path.Combine(appDataDir, "Notes");
        _bookmarksPath = Path.Combine(appDataDir, "bookmarks.json");
        Directory.CreateDirectory(_rootDir);
        Directory.CreateDirectory(_notesDir);
    }

    public string NotesDirectory => _notesDir;

    public string GetNotePath(string? pdfFileName, int page, DateTime? date = null)
    {
        if (!string.IsNullOrWhiteSpace(pdfFileName) && page > 0)
        {
            var folder = Path.Combine(_notesDir, SanitizeFileName(Path.GetFileNameWithoutExtension(pdfFileName)));
            Directory.CreateDirectory(folder);
            return Path.Combine(folder, $"page-{page:D4}.md");
        }

        var stamp = (date ?? DateTime.Today).ToString("yyyy-MM-dd");
        return Path.Combine(_notesDir, $"{stamp}.md");
    }

    public string LoadNote(string? pdfFileName, int page, DateTime? date = null)
    {
        var path = GetNotePath(pdfFileName, page, date);
        if (!File.Exists(path))
            return string.Empty;

        try
        {
            return File.ReadAllText(path);
        }
        catch
        {
            return string.Empty;
        }
    }

    public void SaveNote(string? pdfFileName, int page, string markdown, DateTime? date = null)
    {
        var path = GetNotePath(pdfFileName, page, date);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var text = markdown ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text))
        {
            if (File.Exists(path))
                File.Delete(path);
            return;
        }

        File.WriteAllText(path, text, Encoding.UTF8);
    }

    public void AppendToNote(string? pdfFileName, int page, string addition, DateTime? date = null)
    {
        if (string.IsNullOrWhiteSpace(addition))
            return;

        var existing = LoadNote(pdfFileName, page, date);
        var builder = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(existing))
        {
            builder.Append(existing.TrimEnd());
            builder.AppendLine();
            builder.AppendLine();
        }

        builder.Append(addition.Trim());
        builder.AppendLine();
        SaveNote(pdfFileName, page, builder.ToString(), date);
    }

    public List<BookmarkEntry> LoadBookmarks()
    {
        if (!File.Exists(_bookmarksPath))
            return new List<BookmarkEntry>();

        try
        {
            var json = File.ReadAllText(_bookmarksPath);
            return JsonSerializer.Deserialize<List<BookmarkEntry>>(json, JsonOptions) ?? new List<BookmarkEntry>();
        }
        catch
        {
            return new List<BookmarkEntry>();
        }
    }

    public void SaveBookmarks(IEnumerable<BookmarkEntry> bookmarks)
    {
        var list = bookmarks?.ToList() ?? new List<BookmarkEntry>();
        File.WriteAllText(_bookmarksPath, JsonSerializer.Serialize(list, JsonOptions), Encoding.UTF8);
    }

    public BookmarkEntry AddBookmark(BookmarkEntry entry)
    {
        var list = LoadBookmarks();
        var duplicate = list.FirstOrDefault(b => IsSameTarget(b, entry));
        if (duplicate != null)
            return duplicate;

        list.Insert(0, entry);
        SaveBookmarks(list);
        return entry;
    }

    public void RemoveBookmark(string id)
    {
        var list = LoadBookmarks();
        list.RemoveAll(b => string.Equals(b.Id, id, StringComparison.OrdinalIgnoreCase));
        SaveBookmarks(list);
    }

    public static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = (name ?? "note").ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (invalid.Contains(chars[i]) || chars[i] is '/' or '\\')
                chars[i] = '_';
        }

        var cleaned = new string(chars).Trim();
        cleaned = Regex.Replace(cleaned, @"\s+", " ");
        return string.IsNullOrWhiteSpace(cleaned) ? "note" : cleaned;
    }

    private static bool IsSameTarget(BookmarkEntry a, BookmarkEntry b)
    {
        if (!string.Equals(a.Kind, b.Kind, StringComparison.OrdinalIgnoreCase))
            return false;

        if (string.Equals(a.Kind, "pdf", StringComparison.OrdinalIgnoreCase))
        {
            return string.Equals(a.PdfFileName, b.PdfFileName, StringComparison.OrdinalIgnoreCase)
                   && a.Page == b.Page;
        }

        return string.Equals(a.Book, b.Book, StringComparison.OrdinalIgnoreCase)
               && a.Chapter == b.Chapter
               && a.VerseStart == b.VerseStart
               && a.VerseEnd == b.VerseEnd;
    }
}
