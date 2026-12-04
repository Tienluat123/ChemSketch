namespace ChemSketch.Application.Documents;

public interface IStructureSuggestionProvider
{
    Task<IReadOnlyList<StructureSuggestion>> SuggestAsync(string query, CancellationToken cancellationToken = default);
}
