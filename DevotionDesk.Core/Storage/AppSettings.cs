namespace DevotionDesk.Core.Storage;

public sealed class AppSettings
{
    public string? LastOpenedPdf { get; set; }
    public string Theme { get; set; } = "Light";
    public string BibleTranslation { get; set; } = "kjv";
    public bool BibleCompareEnabled { get; set; }
    public string BibleCompareTranslation { get; set; } = "web";

    public double BibleFontSize { get; set; } = 16;
    public string? LastBibleBook { get; set; }
    public int LastBibleChapter { get; set; } = 1;
    public int LastBibleVerseStart { get; set; } = 1;
    public int LastBibleVerseEnd { get; set; } = 1;

    public bool SidebarCollapsed { get; set; }
    public bool NotesDrawerOpen { get; set; }
    public double SidebarWidth { get; set; } = 260;
    public double BiblePaneWidth { get; set; } = 380;
}
