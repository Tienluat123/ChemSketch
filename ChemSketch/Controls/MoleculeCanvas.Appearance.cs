using Avalonia;
using ChemSketch.Rendering;
using ChemSketch.Rendering.Styles;

namespace ChemSketch.Controls;

public sealed partial class MoleculeCanvas
{
    private DrawingStyle appearance = DrawingStyle.Default;
    private CanvasFeedbackRenderer feedbackRenderer = new(DrawingStyle.Default);
    public DrawingStyle Appearance
    {
        get => appearance;
        set
        {
            if (appearance == value) return;
            value.Validate();
            CancelInteraction();
            appearance = value;
            RebuildRenderers();
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PaperBrushProperty || change.Property == FeedbackBrushProperty)
            RebuildRenderers();
    }

    private void RebuildRenderers()
    {
        renderer = new MoleculeRenderer(PaperBrush, appearance);
        diagramRenderer = new DiagramRenderer(PaperBrush, appearance, FeedbackBrush);
        feedbackRenderer = new CanvasFeedbackRenderer(appearance);
        InvalidateVisual();
    }
}
