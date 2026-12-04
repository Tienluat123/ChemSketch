using ChemSketch.Domain.Geometry;

namespace ChemSketch.Application.Commands.Layout;

public sealed record LayoutObject(Guid[] AtomIds, Guid? DiagramId, DrawingBox Bounds);
