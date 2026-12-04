using ChemSketch.Domain.Geometry;

namespace ChemSketch.Application.Commands.Layout;

public sealed record LayoutMove(Guid[] AtomIds, Guid? DiagramId, Point2D Offset);
