using ChemSketch.Domain.Documents;

namespace ChemSketch.Application.Persistence;

public interface IDocumentSerializer
{
    string Serialize(ChemicalDocument document);
    ChemicalDocument Deserialize(string contents);
}
