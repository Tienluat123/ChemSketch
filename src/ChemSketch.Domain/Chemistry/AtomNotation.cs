namespace ChemSketch.Domain.Chemistry;

/// <summary>Explicit drawing choices attached to an atom; null H count means automatic.</summary>
public sealed record AtomNotation
{
    public int? IsotopeMass
    {
        get; init;
    }
    public int? HydrogenCount
    {
        get; init;
    }
    public bool ShowHydrogens { get; init; } = true;
    public bool UseIsotopeSymbol { get; init; } = true;
    public int LonePairCount
    {
        get; init;
    }
    public int RadicalElectrons
    {
        get; init;
    }
    public PartialCharge PartialCharge
    {
        get; init;
    }
    public AtomLabelKind LabelKind
    {
        get; init;
    }
    public string QueryLabel { get; init; } = "R";
    public string StereoLabel { get; init; } = "";

    public void Validate(Element element)
    {
        if (IsotopeMass is int mass && (mass < element.AtomicNumber || mass > 400)
            || HydrogenCount is < 0 or > 12 || LonePairCount is < 0 or > 8
            || RadicalElectrons is < 0 or > 8 || !Enum.IsDefined(PartialCharge) || !Enum.IsDefined(LabelKind)
            || string.IsNullOrWhiteSpace(QueryLabel) || QueryLabel.Length > 12
            || QueryLabel.Any(char.IsControl) || StereoLabel is not ("" or "R" or "S" or "r" or "s"))
            throw new ArgumentException("Invalid isotope, hydrogen count, electron count or atom label.");
    }
}
