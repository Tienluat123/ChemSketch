namespace ChemSketch.Domain.Chemistry;

public enum BracketKind
{
    Square, Round, Curly
}
public sealed record ChemicalBracket(Guid Id, IReadOnlyList<Guid> AtomIds, BracketKind Kind, string RepeatLabel = "", int Charge = 0);
