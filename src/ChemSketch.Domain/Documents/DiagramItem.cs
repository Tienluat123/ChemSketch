using ChemSketch.Domain.Geometry;

namespace ChemSketch.Domain.Documents;

public sealed class DiagramItem
{
    public DiagramItem(Guid id, DiagramItemKind kind, Point2D start, Point2D end,
        string text = "", string aboveText = "", string belowText = "")
    {
        Id = id;
        Kind = kind;
        Start = start;
        End = end;
        Text = text;
        AboveText = aboveText;
        BelowText = belowText;
    }

    public Guid Id
    {
        get;
    }
    public DiagramItemKind Kind
    {
        get; set;
    }
    public Point2D Start
    {
        get; set;
    }
    public Point2D End
    {
        get; set;
    }
    public string Text
    {
        get; set;
    }
    public string AboveText
    {
        get; set;
    }
    public string BelowText
    {
        get; set;
    }
    // Bend is the signed midpoint displacement divided by the endpoint distance.
    public double Bend { get; set; }
    public DiagramAnchor? StartAnchor { get; set; }
    public DiagramAnchor? EndAnchor { get; set; }
    public bool IsElectronFlow => Kind is DiagramItemKind.ElectronPairArrow or DiagramItemKind.SingleElectronArrow;

    public DiagramItem DeepClone() => new(Id, Kind, Start, End, Text, AboveText, BelowText)
    {
        Bend = Bend, StartAnchor = StartAnchor, EndAnchor = EndAnchor
    };

    public void Validate()
    {
        if (Id == Guid.Empty || !Enum.IsDefined(Kind)
            || !double.IsFinite(Start.X) || !double.IsFinite(Start.Y)
            || !double.IsFinite(End.X) || !double.IsFinite(End.Y)
            || Text is null || AboveText is null || BelowText is null
            || Text.Length > 10000 || AboveText.Length > 10000 || BelowText.Length > 10000)
            throw new ArgumentException("The diagram item has invalid data.");
        if (!double.IsFinite(Bend) || Math.Abs(Bend) > 2)
            throw new ArgumentException("Độ cong phải nằm trong khoảng -2 đến 2.");
        StartAnchor?.Validate();
        EndAnchor?.Validate();
        if (!IsElectronFlow && (StartAnchor is not null || EndAnchor is not null))
            throw new ArgumentException("Chỉ mũi tên cơ chế được bám Atom/Bond.");
        if (Kind is DiagramItemKind.Arrow or DiagramItemKind.EquilibriumArrow
            && Math.Pow(End.X - Start.X, 2) + Math.Pow(End.Y - Start.Y, 2) < 400)
            throw new ArgumentException("Draw an arrow at least 20 units long.");
    }
}
