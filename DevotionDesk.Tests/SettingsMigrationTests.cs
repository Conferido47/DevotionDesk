using DevotionDesk.Core.Storage;

namespace DevotionDesk.Tests;

public class SettingsMigrationTests
{
    [Fact]
    public void LoadSettings_PreservesV1FieldsAndFillsV2Defaults()
    {
        const string v1 = """
        {
          "LastOpenedPdf": "en CTr.pdf",
          "Theme": "Dark",
          "BibleTranslation": "kjv",
          "BibleCompareEnabled": true,
          "BibleCompareTranslation": "web"
        }
        """;

        var settings = SettingsMigrator.LoadSettings(v1);
        Assert.Equal("en CTr.pdf", settings.LastOpenedPdf);
        Assert.Equal("Dark", settings.Theme);
        Assert.Equal("kjv", settings.BibleTranslation);
        Assert.True(settings.BibleCompareEnabled);
        Assert.Equal("web", settings.BibleCompareTranslation);
        Assert.Equal(16, settings.BibleFontSize);
        Assert.Equal(1, settings.LastBibleChapter);
        Assert.False(settings.SidebarCollapsed);
    }

    [Fact]
    public void LoadPdfReaderState_KeepsExistingPageAndScale()
    {
        const string json = """
        {
          "en CTr.pdf": { "Page": 42, "Scale": 1.25 }
        }
        """;

        var states = SettingsMigrator.LoadPdfReaderState(json);
        Assert.True(states.ContainsKey("en CTr.pdf"));
        Assert.Equal(42, states["en CTr.pdf"].Page);
        Assert.Equal(1.25, states["en CTr.pdf"].Scale);
    }

    [Fact]
    public void LoadSettings_AcceptsSepiaTheme()
    {
        var settings = SettingsMigrator.LoadSettings("""{ "Theme": "paper" }""");
        Assert.Equal("Sepia", settings.Theme);
    }
}
