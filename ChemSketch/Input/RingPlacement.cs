using System;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Input;

public sealed record RingPlacement(
    Point2D PointerPosition,
    Guid? BondId,
    Guid? AtomId,
    Point2D[] Vertices,
    Atom[] SharedAtoms,
    bool KeepTool = false,
    RingTemplate Template = RingTemplate.Polygon,
    double Rotation = 0)
{
    public int SharedAtomCount => SharedAtoms.Length;
}
