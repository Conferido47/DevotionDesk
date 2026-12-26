using DevotionDesk.Core.Pdf;

namespace DevotionDesk.Tests;

public class PdfTitleFormatterTests
{
    [Fact]
    public void PreferDisplayName_UsesAliasThenMetadataThenFileName()
    {
        Assert.Equal("My Copy", PdfTitleFormatter.PreferDisplayName("My Copy", "Christ Triumphant", "en CTr.pdf"));
        Assert.Equal("Christ Triumphant", PdfTitleFormatter.PreferDisplayName(null, "Christ Triumphant", "en CTr.pdf"));
        Assert.Equal("CTr", PdfTitleFormatter.PreferDisplayName(null, "en CTr", "en CTr.pdf"));
    }

    [Fact]
    public void FromFileName_StripsLanguagePrefixAndSeparators()
    {
        Assert.Equal("Christ Triumphant", PdfTitleFormatter.FromFileName("Christ_Triumphant.pdf"));
        Assert.Equal("Morning Watch", PdfTitleFormatter.FromFileName("en-Morning-Watch.pdf"));
    }
}
