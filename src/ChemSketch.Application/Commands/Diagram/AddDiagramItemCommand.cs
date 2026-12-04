using ChemSketch.Application.Documents;
using ChemSketch.Domain.Documents;

namespace ChemSketch.Application.Commands.Diagram;

public sealed class AddDiagramItemCommand(DiagramItem item) : IDocumentCommand
{
    private readonly DiagramItem snapshot = item.DeepClone();
    public Guid CreatedId => snapshot.Id;
    public void Execute(DocumentSession session) => session.Document.AddDiagramItem(snapshot.DeepClone());
}
