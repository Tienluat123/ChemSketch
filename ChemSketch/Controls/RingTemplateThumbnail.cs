using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;
using ChemSketch.Rendering;

namespace ChemSketch.Controls;

public sealed class RingTemplateThumbnail : Control
{
    public static readonly StyledProperty<RingTemplate> TemplateProperty =
        AvaloniaProperty.Register<RingTemplateThumbnail, RingTemplate>(nameof(Template));
    public static readonly StyledProperty<int> RingSizeProperty =
        AvaloniaProperty.Register<RingTemplateThumbnail, int>(nameof(RingSize), 6);
    private readonly MoleculeRenderer renderer = new();

    static RingTemplateThumbnail()
    {
        AffectsRender<RingTemplateThumbnail>(TemplateProperty, RingSizeProperty);
    }

    public RingTemplate Template { get => GetValue(TemplateProperty); set => SetValue(TemplateProperty, value); }
    public int RingSize { get => GetValue(RingSizeProperty); set => SetValue(RingSizeProperty, value); }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Bounds.Width <= 16 || Bounds.Height <= 16)
        {
            return;
        }

        var size = RingTemplateCatalog.Get(Template).Size ?? RingSize;
        var vertices = RingTemplateGeometry.Create(default, size, Template);
        var boundsPoints = Template == RingTemplate.Norbornane
            ? vertices.Append(RingTemplateGeometry.BridgePosition(vertices)).ToArray() : vertices;
        var left = boundsPoints.Min(point => point.X);
        var top = boundsPoints.Min(point => point.Y);
        var width = boundsPoints.Max(point => point.X) - left;
        var height = boundsPoints.Max(point => point.Y) - top;
        var scale = Math.Min((Bounds.Width - 16) / width, (Bounds.Height - 16) / height);
        var transform = new Matrix(scale, 0, 0, scale,
            (Bounds.Width - width * scale) / 2 - left * scale,
            (Bounds.Height - height * scale) / 2 - top * scale);
        using (context.PushTransform(transform))
        {
            renderer.RenderRingPreview(context, vertices, Array.Empty<Atom>(), Template, opacity: 1);
        }
    }
}
