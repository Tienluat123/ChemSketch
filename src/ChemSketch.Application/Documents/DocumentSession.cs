using ChemSketch.Application.Commands;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;

namespace ChemSketch.Application.Documents;

public sealed class DocumentSession
{
    private readonly DocumentHistory undoHistory;
    private readonly DocumentHistory redoHistory;
    private long currentRevision;
    private long savedRevision;
    private long nextRevision;

    public DocumentSession(ChemicalDocument document, int historyCapacity = 100)
    {
        ArgumentNullException.ThrowIfNull(document);
        Document = document;
        undoHistory = new DocumentHistory(historyCapacity);
        redoHistory = new DocumentHistory(historyCapacity);
        HistoryCapacity = historyCapacity;
    }

    public event EventHandler? Changed;
    public int HistoryCapacity { get; }
    public int UndoCount => undoHistory.Count;
    public int RedoCount => redoHistory.Count;

    public ChemicalDocument Document { get; private set; }
    public bool IsDirty => currentRevision != savedRevision;
    public bool CanUndo => undoHistory.Count > 0;
    public bool CanRedo => redoHistory.Count > 0;
    public long Revision => currentRevision;

    public void MarkRecovered()
    {
        currentRevision = ++nextRevision;
        Changed?.Invoke(this, EventArgs.Empty);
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
            Changed?.Invoke(this, EventArgs.Empty);
            throw;
        }

        undoHistory.Push(before);
        redoHistory.Clear();
        currentRevision = ++nextRevision;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public bool Undo()
    {
        if (!undoHistory.TryPop(out var previous))
        {
            return false;
        }

        redoHistory.Push(CaptureState());
        RestoreState(previous);
        Changed?.Invoke(this, EventArgs.Empty);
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
        Changed?.Invoke(this, EventArgs.Empty);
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
        Changed?.Invoke(this, EventArgs.Empty);
    }

    internal void MarkSaved(DocumentState state)
    {
        savedRevision = state.Revision;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    internal DocumentState CaptureState() => new(Document.DeepClone(), currentRevision);

    private void RestoreState(DocumentState state)
    {
        Document = state.Document;
        currentRevision = state.Revision;
    }
}
