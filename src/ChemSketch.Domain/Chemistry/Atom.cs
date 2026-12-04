using ChemSketch.Domain.Geometry;

namespace ChemSketch.Domain.Chemistry;

public sealed class Atom
{
    public Atom(Guid id, Element element, Point2D position, int charge = 0, bool showCarbonLabel = false, AtomNotation? notation = null)
    {
        Id = id;
        Element = element;
        Position = position;
        Charge = charge;
        ShowCarbonLabel = showCarbonLabel;
        Notation = notation ?? new AtomNotation();
    }

    public Guid Id
    {
        get;
    }
    public Element Element
    {
        get; set;
    }
    public Point2D Position
    {
        get; set;
    }
    public int Charge
    {
        get; set;
    }
    public bool ShowCarbonLabel
    {
        get; set;
    }
    public AtomNotation Notation
    {
        get; set;
    }
    public Atom DeepClone() => new(Id, Element, Position, Charge, ShowCarbonLabel, Notation);

}
