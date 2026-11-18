using ChemSketch.Application.Documents;

namespace ChemSketch.Application.Commands;

public interface IDocumentCommand
{
    void Execute(DocumentSession session);
}
