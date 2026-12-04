using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace ChemSketch.Controls;

/// <summary>Preview only. The checkerboard is never passed to the image exporter.</summary>
public sealed class TransparencyBackdrop : Control
{
    public static readonly StyledProperty<IBrush?> LightBrushProperty =
        AvaloniaProperty.Register<TransparencyBackdrop, IBrush?>(nameof(LightBrush));
    public static readonly StyledProperty<IBrush?> DarkBrushProperty =
        AvaloniaProperty.Register<TransparencyBackdrop, IBrush?>(nameof(DarkBrush));

    static TransparencyBackdrop() => AffectsRender<TransparencyBackdrop>(LightBrushProperty, DarkBrushProperty);
    public IBrush? LightBrush
    {
        get => GetValue(LightBrushProperty); set => SetValue(LightBrushProperty, value);
    }
    public IBrush? DarkBrush
    {
        get => GetValue(DarkBrushProperty); set => SetValue(DarkBrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var drawing = new DrawingGroup();
        drawing.Children.Add(new GeometryDrawing { Brush = LightBrush, Geometry = new RectangleGeometry(new Rect(0, 0, 24, 24)) });
        drawing.Children.Add(new GeometryDrawing { Brush = DarkBrush, Geometry = new RectangleGeometry(new Rect(0, 0, 12, 12)) });
        drawing.Children.Add(new GeometryDrawing { Brush = DarkBrush, Geometry = new RectangleGeometry(new Rect(12, 12, 12, 12)) });
        var tile = new DrawingBrush
        {
            Drawing = drawing,
            TileMode = TileMode.Tile,
            SourceRect = new RelativeRect(0, 0, 24, 24, RelativeUnit.Absolute),
            DestinationRect = new RelativeRect(0, 0, 24, 24, RelativeUnit.Absolute),
            Stretch = Stretch.None
        };
        context.FillRectangle(tile, new Rect(Bounds.Size));
    }
}
