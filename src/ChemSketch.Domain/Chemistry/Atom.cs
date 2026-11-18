using ChemSketch.Domain.Geometry;

namespace ChemSketch.Domain.Chemistry;

public sealed class Atom
{
    public Atom(Guid id, Element element, Point2D position, int charge = 0)
    {
        Id = id;
        Element = element;
        Position = position;
        Charge = charge;
    }

    public Guid Id { get; }
    public Element Element { get; }
    public Point2D Position { get; set; }
    public int Charge { get; set; }
}
