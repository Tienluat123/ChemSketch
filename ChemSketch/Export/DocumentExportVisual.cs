using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using ChemSketch.Domain.Documents;
using ChemSketch.Rendering;
using ChemSketch.Rendering.Styles;

namespace ChemSketch.Export;

public sealed class DocumentExportVisual : Control
{
    private readonly ChemicalDocument document;
    private readonly Rect contentBounds;
    private readonly bool transparent;
    private readonly MoleculeRenderer molecules;
    private readonly DiagramRenderer diagram;

    public DocumentExportVisual(ChemicalDocument document, Rect contentBounds, bool transparent, DrawingStyle? style = null)
    {
        this.document = document;
        this.contentBounds = contentBounds;
        this.transparent = transparent;
        // Export dimensions come from document bounds, independent of a window's DPI/layout rounding.
        UseLayoutRounding = false;
        var paper = transparent ? Brushes.Transparent : Brushes.White;
        molecules = new MoleculeRenderer(paper, style);
        diagram = new DiagramRenderer(paper, style);
        Width = contentBounds.Width;
        Height = contentBounds.Height;
    }

    public override void Render(DrawingContext context)
    {
        if (!transparent)
            context.FillRectangle(Brushes.White, new Rect(Bounds.Size));
        using (context.PushTransform(Matrix.CreateTranslation(-contentBounds.X, -contentBounds.Y)))
        {
            molecules.Render(context, document, atom => atom.Position, null, null, null);
            foreach (var item in document.DiagramItems)
                diagram.Render(context, item, document: document);
        }
    }
}
