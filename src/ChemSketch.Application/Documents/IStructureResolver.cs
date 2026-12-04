namespace ChemSketch.Application.Documents;

public interface IStructureResolver
{
    Task<ResolvedStructure> ResolveAsync(string nameOrCid, CancellationToken cancellationToken = default);
}
