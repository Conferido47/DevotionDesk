namespace DevotionDesk.Core.Storage;

public sealed class PdfReaderState
{
    public int Page { get; set; } = 1;
    public double Scale { get; set; } = 1.0;
}
