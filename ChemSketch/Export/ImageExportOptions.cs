namespace ChemSketch.Export;

public enum ImageExportFormat
{
    Png, Svg
}

public sealed record ImageExportOptions(ImageExportFormat Format = ImageExportFormat.Png,
    bool Transparent = true, bool SelectionOnly = false, int PngScale = 2);
