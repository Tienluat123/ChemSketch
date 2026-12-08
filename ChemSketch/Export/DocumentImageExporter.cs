using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Skia.Helpers;
using ChemSketch.Domain.Documents;
using ChemSketch.Rendering.Documents;
using ChemSketch.Rendering.Styles;
using SkiaSharp;

namespace ChemSketch.Export;

public static class DocumentImageExporter
{
    public static DocumentExportVisual CreateVisual(ChemicalDocument document, bool transparent, DrawingStyle? style = null)
    {
        style ??= DrawingStyle.Default;
        style.Validate();
        var snapshot = document.DeepClone();
        var bounds = DocumentDrawingBounds.Measure(snapshot, style)
            ?? throw new InvalidOperationException("Bản vẽ chưa có nội dung để xuất.");
        if (bounds.Width > 20000 || bounds.Height > 20000 || !double.IsFinite(bounds.Width + bounds.Height))
            throw new InvalidOperationException("Bản vẽ quá lớn để xuất. Hãy chọn một phần nhỏ hơn.");
        var visual = new DocumentExportVisual(snapshot, bounds, transparent, style);
        visual.Measure(bounds.Size);
        visual.Arrange(new Rect(bounds.Size));
        return visual;
    }

    public static RenderTargetBitmap RenderPng(ChemicalDocument document, bool transparent, double scale = 2, DrawingStyle? style = null)
    {
        var visual = CreateVisual(document, transparent, style);
        var width = (int)Math.Ceiling(visual.Bounds.Width * scale);
        var height = (int)Math.Ceiling(visual.Bounds.Height * scale);
        if (width <= 0 || height <= 0 || (long)width * height > 64_000_000)
            throw new InvalidOperationException("Ảnh quá lớn. Hãy giảm độ phân giải hoặc xuất một phần.");
        var bitmap = new RenderTargetBitmap(new PixelSize(width, height), new Vector(96 * scale, 96 * scale));
        bitmap.Render(visual);
        return bitmap;
    }

    public static async Task<byte[]> RenderSvgAsync(ChemicalDocument document, bool transparent, DrawingStyle? style = null)
    {
        var visual = CreateVisual(document, transparent, style);
        using var stream = new SKDynamicMemoryWStream();
        using (var canvas = SKSvgCanvas.Create(new SKRect(0, 0, (float)visual.Bounds.Width, (float)visual.Bounds.Height), stream))
        {
            await DrawingContextHelper.RenderAsync(canvas, visual);
        }
        using var data = stream.DetachAsData();
        return data.ToArray();
    }
}
