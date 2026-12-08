using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using ChemSketch.Rendering;

namespace ChemSketch.Input;

/// <summary>Owns pan pointer capture and trackpad/wheel navigation; never edits the drawing.</summary>
public sealed class CanvasNavigationController
{
    private readonly Control surface;
    private readonly CanvasViewport viewport;
    private readonly Func<bool> drawingGestureActive;
    private readonly Action zoomChanged;
    private IPointer? pointer;
    private Point lastPosition;
    public bool IsPanMode { get; private set; }
    public bool IsPanning => pointer is not null;

    public CanvasNavigationController(Control surface, CanvasViewport viewport, Func<bool> drawingGestureActive, Action zoomChanged)
    {
        this.surface = surface;
        this.viewport = viewport;
        this.drawingGestureActive = drawingGestureActive;
        this.zoomChanged = zoomChanged;
    }

    public void BeginMode() => IsPanMode = true;
    public void EndMode() { IsPanMode = false; CancelPan(); }

    public bool BeginPan(PointerPressedEventArgs args)
    {
        if (!IsPanMode || !args.GetCurrentPoint(surface).Properties.IsLeftButtonPressed) return false;
        CancelPan();
        pointer = args.Pointer;
        lastPosition = args.GetPosition(surface);
        pointer.Capture(surface);
        args.Handled = true;
        return true;
    }

    public bool MovePan(PointerEventArgs args)
    {
        if (pointer is null || pointer != args.Pointer) return false;
        if (pointer.Captured != surface || !args.GetCurrentPoint(surface).Properties.IsLeftButtonPressed)
            CancelPan();
        else
            PanTo(args.GetPosition(surface));
        args.Handled = true;
        return true;
    }

    public bool ReleasePan(PointerReleasedEventArgs args)
    {
        if (pointer is null || pointer != args.Pointer || args.InitialPressMouseButton != MouseButton.Left) return false;
        PanTo(args.GetPosition(surface));
        CancelPan();
        args.Handled = true;
        return true;
    }

    public void CaptureLost(IPointer lost)
    {
        if (pointer == lost) CancelPan();
    }

    public void CancelPan()
    {
        var captured = pointer;
        pointer = null;
        if (captured?.Captured == surface) captured.Capture(null);
    }

    public void Wheel(PointerWheelEventArgs args)
    {
        if (args.Delta.X == 0 && args.Delta.Y == 0) return;
        if ((args.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
        {
            if (args.Delta.Y != 0) ZoomAt(args.GetPosition(surface), Math.Pow(1.1, args.Delta.Y));
        }
        else if (!drawingGestureActive() && !IsPanning)
        {
            viewport.PanBy(args.Delta * 50);
            surface.InvalidateVisual();
        }
        args.Handled = true;
    }

    public void ZoomAt(Point anchor, double factor)
    {
        // Keep the anchor stable while a drawing or pan gesture is in progress.
        if (!drawingGestureActive() && !IsPanning && viewport.ZoomAt(anchor, factor))
        {
            surface.InvalidateVisual();
            zoomChanged();
        }
    }

    private void PanTo(Point point)
    {
        viewport.PanBy(point - lastPosition);
        lastPosition = point;
        surface.InvalidateVisual();
    }
}
