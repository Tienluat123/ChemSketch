using ChemSketch.Application.Documents;
using ChemSketch.Domain.Documents;

namespace ChemSketch.Application.Commands.Diagram;

public sealed class EditDiagramItemCommand(DiagramItem item) : IDocumentCommand
{
    private readonly DiagramItem snapshot = item.DeepClone();
    public void Execute(DocumentSession session)
    {
        snapshot.Validate();
        session.Document.ValidateMechanismAnchors(snapshot);
        var target = session.Document.DiagramItems.FirstOrDefault(item => item.Id == snapshot.Id)
            ?? throw new InvalidOperationException("The diagram item does not exist.");
        target.Bend = snapshot.Bend;
        target.StartAnchor = snapshot.StartAnchor;
        target.EndAnchor = snapshot.EndAnchor;
        target.Kind = snapshot.Kind;
        target.Start = snapshot.Start;
        target.End = snapshot.End;
        target.Text = snapshot.Text;
        target.AboveText = snapshot.AboveText;
        target.BelowText = snapshot.BelowText;
    }
}
