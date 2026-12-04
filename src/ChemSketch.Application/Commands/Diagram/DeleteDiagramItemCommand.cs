using ChemSketch.Application.Documents;

namespace ChemSketch.Application.Commands.Diagram;

public sealed class DeleteDiagramItemCommand(Guid id) : IDocumentCommand
{
    public void Execute(DocumentSession session) => session.Document.RemoveDiagramItem(id);
}
