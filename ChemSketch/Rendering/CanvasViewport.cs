using System;
using Avalonia;

namespace ChemSketch.Rendering;

public sealed class CanvasViewport
{
    private const double MinimumZoom = 0.01;
    private const double MaximumZoom = 4;
    private Vector offset;

    public double Zoom { get; private set; } = 1;
    public Matrix Transform => new(Zoom, 0, 0, Zoom, offset.X, offset.Y);

    public Point ToDocument(Point screenPoint)
    {
        return new Point((screenPoint.X - offset.X) / Zoom, (screenPoint.Y - offset.Y) / Zoom);
    }

    public Point ToScreen(Point documentPoint)
    {
        return new Point(documentPoint.X * Zoom + offset.X, documentPoint.Y * Zoom + offset.Y);
    }

    public bool ZoomAt(Point screenAnchor, double zoomFactor)
    {
        if (!double.IsFinite(zoomFactor) || zoomFactor <= 0)
        {
            return false;
        }

        var newZoom = Math.Clamp(Zoom * zoomFactor, MinimumZoom, MaximumZoom);
        if (newZoom == Zoom)
        {
            return false;
        }

        // Keep the document point under the cursor at the same screen position.
        var documentAnchor = ToDocument(screenAnchor);
        Zoom = newZoom;
        offset = new Vector(screenAnchor.X - documentAnchor.X * Zoom, screenAnchor.Y - documentAnchor.Y * Zoom);
        return true;
    }

    public void PanBy(Vector screenDelta)
    {
        offset += screenDelta;
    }

    public void Reset()
    {
        Zoom = 1;
        offset = default;
    }

    public void Fit(Rect content, Size viewport, double padding = 32)
    {
        if (viewport.Width <= padding * 2 || viewport.Height <= padding * 2 || content.Width <= 0 || content.Height <= 0)
            return;
        Zoom = Math.Clamp(Math.Min((viewport.Width - padding * 2) / content.Width, (viewport.Height - padding * 2) / content.Height), MinimumZoom, MaximumZoom);
        offset = new(viewport.Width / 2 - content.Center.X * Zoom, viewport.Height / 2 - content.Center.Y * Zoom);
    }
}
