namespace ChemSketch.Domain.Chemistry;

public static class RingTemplateCatalog
{
    public static IReadOnlyList<RingTemplateInfo> All { get; } = Array.AsReadOnly(new RingTemplateInfo[]
    {
        new(RingTemplate.Polygon, "Polygon", null, "3–24 Atom · vòng đều"),
        new(RingTemplate.Benzene, "Benzene", 6, "6 Atom · Bond đôi xen kẽ"),
        new(RingTemplate.Aromatic, "Aromatic circle", 6, "6 Atom · vòng thơm"),
        new(RingTemplate.Chair, "Chair A", 6, "6 Atom · cyclohexane"),
        new(RingTemplate.ChairFlipped, "Chair B", 6, "6 Atom · cyclohexane"),
        new(RingTemplate.Boat, "Boat", 6, "6 Atom · cyclohexane"),
        new(RingTemplate.TwistBoat, "Twist boat", 6, "6 Atom · cyclohexane"),
        new(RingTemplate.Norbornane, "Norbornane", 6, "7 Atom · hệ cầu", 1),
        new(RingTemplate.Envelope5, "Envelope", 5, "5 Atom · cyclopentane"),
        new(RingTemplate.TwistChair7, "Twist-chair", 7, "7 Atom · cycloheptane"),
        new(RingTemplate.BoatChair8, "Boat-chair", 8, "8 Atom · cyclooctane"),
        new(RingTemplate.Crown8, "Crown", 8, "8 Atom · cyclooctane")
    });

    public static RingTemplateInfo Get(RingTemplate template) => All.FirstOrDefault(info => info.Template == template)
        ?? throw new ArgumentOutOfRangeException(nameof(template), "Unknown ring template.");

    // Foreground strokes communicate perspective; they do not assign stereochemistry.
    public static BondStyle EdgeStyle(RingTemplate template, int index)
    {
        var foreground = template switch
        {
            RingTemplate.Envelope5 => index == 2,
            RingTemplate.TwistChair7 => index is >= 3 and <= 5,
            RingTemplate.BoatChair8 => index is >= 5 and <= 7,
            RingTemplate.Crown8 => index is >= 4 and <= 7,
            _ => false
        };
        return foreground ? BondStyle.Bold : BondStyle.Plain;
    }
}
