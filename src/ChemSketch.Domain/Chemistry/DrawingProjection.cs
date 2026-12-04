namespace ChemSketch.Domain.Chemistry;

public enum ProjectionKind
{
    Fischer, NewmanStaggered, NewmanEclipsed, Sawhorse, Haworth5, Haworth6
}
public sealed record DrawingProjection(Guid Id, ProjectionKind Kind, IReadOnlyList<Guid> AtomIds)
{
    public int CoreCount => Kind switch { ProjectionKind.Fischer => 1, ProjectionKind.Haworth5 => 5, ProjectionKind.Haworth6 => 6, _ => 2 };
}
