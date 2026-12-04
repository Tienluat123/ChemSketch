using ChemSketch.Application.Commands;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;

namespace ChemSketch.Application.Documents;

public sealed class DocumentSession
{
    private readonly Stack<DocumentState> undoHistory = new();
    private readonly Stack<DocumentState> redoHistory = new();
    private long currentRevision;
    private long savedRevision;
    private long nextRevision;

    public DocumentSession(ChemicalDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        Document = document;
    }

    public ChemicalDocument Document { get; private set; }
    public bool IsDirty => currentRevision != savedRevision;
    public bool CanUndo => undoHistory.Count > 0;
    public bool CanRedo => redoHistory.Count > 0;
    public long Revision => currentRevision;

    public void MarkRecovered()
    {
        currentRevision = ++nextRevision;
    }

    public void Execute(IDocumentCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        var before = CaptureState();
        try
        {
            command.Execute(this);
            Document.SynchronizeMechanisms();
        }
        catch
        {
            RestoreState(before);
            throw;
        }

        undoHistory.Push(before);
        redoHistory.Clear();
        currentRevision = ++nextRevision;
    }

    public bool Undo()
    {
        if (!undoHistory.TryPop(out var previous))
        {
            return false;
        }

        redoHistory.Push(CaptureState());
        RestoreState(previous);
        return true;
    }

    public bool Redo()
    {
        if (!redoHistory.TryPop(out var next))
        {
            return false;
        }

        undoHistory.Push(CaptureState());
        RestoreState(next);
        return true;
    }

    public Molecule GetOrCreateActiveMolecule()
    {
        var molecule = Document.Molecules.FirstOrDefault();
        if (molecule is not null)
        {
            return molecule;
        }

        molecule = new Molecule();
        Document.AddMolecule(molecule);
        return molecule;
    }

    public void MarkSaved()
    {
        savedRevision = currentRevision;
    }

    internal void MarkSaved(DocumentState state)
    {
        savedRevision = state.Revision;
    }

    internal DocumentState CaptureState() => new(Document.DeepClone(), currentRevision);

    private void RestoreState(DocumentState state)
    {
        Document = state.Document;
        currentRevision = state.Revision;
    }
}
