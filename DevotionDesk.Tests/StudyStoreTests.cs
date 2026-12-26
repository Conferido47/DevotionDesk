using DevotionDesk.Core.Storage;

namespace DevotionDesk.Tests;

public class StudyStoreTests
{
    [Fact]
    public void Notes_RoundTripMarkdownPerPdfPage()
    {
        var root = CreateTempDir();
        try
        {
            var store = new StudyStore(root);
            store.SaveNote("en CTr.pdf", 12, "# Page 12\nRemember John 3:16");

            var loaded = store.LoadNote("en CTr.pdf", 12);
            Assert.Contains("Remember John 3:16", loaded);

            var path = store.GetNotePath("en CTr.pdf", 12);
            Assert.StartsWith(Path.Combine(root, "Notes"), path);
            Assert.EndsWith("page-0012.md", path);
            Assert.True(File.Exists(path));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Notes_AppendVerseCreatesReadableMarkdown()
    {
        var root = CreateTempDir();
        try
        {
            var store = new StudyStore(root);
            store.AppendToNote("daily.pdf", 3, "> John 3:16 — For God so loved the world");
            store.AppendToNote("daily.pdf", 3, "Personal reflection");

            var loaded = store.LoadNote("daily.pdf", 3);
            Assert.Contains("John 3:16", loaded);
            Assert.Contains("Personal reflection", loaded);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Bookmarks_PersistPdfPagesAndBiblePassages()
    {
        var root = CreateTempDir();
        try
        {
            var store = new StudyStore(root);
            store.AddBookmark(new BookmarkEntry
            {
                Kind = "pdf",
                Title = "Christ Triumphant · p. 12",
                PdfFileName = "en CTr.pdf",
                Page = 12
            });
            store.AddBookmark(new BookmarkEntry
            {
                Kind = "bible",
                Title = "Romans 8:28",
                Book = "Romans",
                Chapter = 8,
                VerseStart = 28,
                VerseEnd = 28
            });

            var reloaded = new StudyStore(root).LoadBookmarks();
            Assert.Equal(2, reloaded.Count);
            Assert.Contains(reloaded, b => b.Kind == "pdf" && b.Page == 12);
            Assert.Contains(reloaded, b => b.Kind == "bible" && b.Book == "Romans");

            store.RemoveBookmark(reloaded[0].Id);
            Assert.Single(new StudyStore(root).LoadBookmarks());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "DevotionDeskTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }
}
