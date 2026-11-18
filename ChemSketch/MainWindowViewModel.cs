using System;
using System.Linq;
using System.Threading.Tasks;
using ChemSketch.Application.Commands;
using ChemSketch.Application.Documents;
using ChemSketch.Application.Persistence;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;
using ChemSketch.Input;

namespace ChemSketch;

public sealed class MainWindowViewModel
{
    private readonly SaveDocumentService documentSaver;
    private readonly OpenDocumentService documentOpener;

    public MainWindowViewModel(SaveDocumentService documentSaver, OpenDocumentService documentOpener)
    {
        ArgumentNullException.ThrowIfNull(documentSaver);
        ArgumentNullException.ThrowIfNull(documentOpener);
        this.documentSaver = documentSaver;
        this.documentOpener = documentOpener;
        Session = new DocumentSession(
            new ChemicalDocument(Guid.NewGuid(), "Untitled molecule"));
    }

    public DocumentSession Session { get; private set; }
    public Element SelectedElement { get; private set; } = Element.Carbon;
    public BondOrder SelectedBondOrder { get; private set; } = BondOrder.Single;
    public CanvasTool SelectedTool { get; private set; } = CanvasTool.Atom;
    public Guid? SelectedAtomId { get; private set; }
    public Guid? SelectedBondId { get; private set; }
    public Guid? PendingBondStartAtomId { get; private set; }
    public string? StatusMessage { get; private set; }
    public bool IsSaving { get; private set; }
    public bool IsOpening { get; private set; }
    public bool CanUndo => Session.CanUndo;
    public bool CanRedo => Session.CanRedo;
    public int AtomCount => Session.Document.Molecules.Sum(molecule => molecule.Atoms.Count);
    public int BondCount => Session.Document.Molecules.Sum(molecule => molecule.Bonds.Count);

    public void SelectElement(Element element)
    {
        SelectedElement = element;
        SelectedTool = CanvasTool.Atom;
        SelectedAtomId = null;
        SelectedBondId = null;
        PendingBondStartAtomId = null;
        StatusMessage = null;
    }

    public void SelectBondTool()
    {
        SelectedTool = CanvasTool.Bond;
        SelectedAtomId = null;
        SelectedBondId = null;
        PendingBondStartAtomId = null;
        StatusMessage = null;
    }

    public void SelectBondOrder(BondOrder order)
    {
        if (order is not (BondOrder.Single or BondOrder.Double or BondOrder.Triple))
        {
            throw new ArgumentOutOfRangeException(nameof(order), "Choose Single, Double, or Triple.");
        }

        StatusMessage = null;
        if (SelectedTool == CanvasTool.Select && SelectedBondId is Guid bondId)
        {
            var bond = FindBond(bondId);
            if (bond is not null && bond.Order == order)
            {
                SelectedBondOrder = order;
                return;
            }

            try
            {
                Session.Execute(new ChangeBondOrderCommand(bondId, order));
                SelectedBondOrder = order;
            }
            catch (InvalidOperationException exception)
            {
                StatusMessage = exception.Message;
            }

            return;
        }

        SelectedBondOrder = order;
        SelectBondTool();
    }

    public void SelectSelectionTool()
    {
        SelectedTool = CanvasTool.Select;
        SelectedAtomId = null;
        SelectedBondId = null;
        PendingBondStartAtomId = null;
        StatusMessage = null;
    }

    public void SelectAtom(Guid? atomId)
    {
        if (SelectedTool != CanvasTool.Select)
        {
            return;
        }

        SelectedBondId = null;
        SelectedAtomId = atomId is Guid selectedId
            && Session.Document.Molecules.Any(molecule => molecule.ContainsAtom(selectedId))
                ? selectedId
                : null;
        StatusMessage = null;
    }

    public void SelectBond(Guid? bondId)
    {
        if (SelectedTool != CanvasTool.Select)
        {
            return;
        }

        var bond = bondId is Guid selectedId ? FindBond(selectedId) : null;
        SelectedAtomId = null;
        SelectedBondId = bond?.Id;
        if (bond is not null)
        {
            SelectedBondOrder = bond.Order;
        }

        StatusMessage = null;
    }

    public void PlaceAtom(Point2D position)
    {
        StatusMessage = null;
        var command = new AddAtomCommand(SelectedElement, position);
        Session.Execute(command);
    }

    public void MoveAtom(Guid atomId, Point2D position)
    {
        if (SelectedTool != CanvasTool.Select)
        {
            return;
        }

        StatusMessage = null;
        var atom = Session.Document.Molecules
            .SelectMany(molecule => molecule.Atoms)
            .FirstOrDefault(candidate => candidate.Id == atomId);
        if (atom is not null && atom.Position == position)
        {
            return;
        }

        try
        {
            Session.Execute(new MoveAtomCommand(atomId, position));
            SelectedAtomId = atomId;
            SelectedBondId = null;
        }
        catch (InvalidOperationException exception)
        {
            StatusMessage = exception.Message;
        }
    }

    public void DeleteSelection()
    {
        if (SelectedTool != CanvasTool.Select)
        {
            return;
        }

        IDocumentCommand command;
        if (SelectedAtomId is Guid atomId)
        {
            command = new DeleteAtomCommand(atomId);
        }
        else if (SelectedBondId is Guid bondId)
        {
            command = new DeleteBondCommand(bondId);
        }
        else
        {
            return;
        }

        StatusMessage = null;
        try
        {
            Session.Execute(command);
        }
        catch (InvalidOperationException exception)
        {
            StatusMessage = exception.Message;
        }
        finally
        {
            SelectedAtomId = null;
            SelectedBondId = null;
            PendingBondStartAtomId = null;
        }
    }

    public void SelectAtomForBond(Guid atomId)
    {
        if (SelectedTool != CanvasTool.Bond)
        {
            return;
        }

        StatusMessage = null;

        if (PendingBondStartAtomId is null)
        {
            PendingBondStartAtomId = atomId;
            return;
        }

        if (PendingBondStartAtomId == atomId)
        {
            return;
        }

        var command = new AddBondCommand(PendingBondStartAtomId.Value, atomId, SelectedBondOrder);
        try
        {
            Session.Execute(command);
        }
        catch (InvalidOperationException exception)
        {
            StatusMessage = exception.Message;
        }
        finally
        {
            PendingBondStartAtomId = null;
        }
    }

    public async Task SaveAsync(string filePath)
    {
        if (IsSaving || IsOpening)
        {
            return;
        }

        IsSaving = true;
        StatusMessage = null;
        try
        {
            await documentSaver.SaveAsync(Session, filePath);
            StatusMessage = Session.IsDirty
                ? "Saved. Changes made during saving are still unsaved."
                : "Saved.";
        }
        catch (Exception exception)
        {
            ReportSaveFailure(exception.Message);
        }
        finally
        {
            IsSaving = false;
        }
    }

    public void ReportSaveFailure(string message)
    {
        StatusMessage = $"Save failed: {message}";
    }

    public async Task<ChemicalDocument?> ReadDocumentAsync(string filePath)
    {
        if (IsSaving || IsOpening)
        {
            return null;
        }

        IsOpening = true;
        StatusMessage = null;
        try
        {
            return await documentOpener.OpenAsync(filePath);
        }
        catch (Exception exception)
        {
            ReportOpenFailure(exception.Message);
            return null;
        }
        finally
        {
            IsOpening = false;
        }
    }

    public void OpenDocument(ChemicalDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (IsSaving || IsOpening)
        {
            throw new InvalidOperationException("Wait for the current file operation to finish.");
        }

        Session = new DocumentSession(document);
        SelectSelectionTool();
        StatusMessage = "Opened.";
    }

    public void ReportOpenFailure(string message)
    {
        StatusMessage = $"Open failed: {message}";
    }

    public void Undo()
    {
        Session.Undo();
        SelectedAtomId = null;
        SelectedBondId = null;
        PendingBondStartAtomId = null;
        StatusMessage = null;
    }

    public void Redo()
    {
        Session.Redo();
        SelectedAtomId = null;
        SelectedBondId = null;
        PendingBondStartAtomId = null;
        StatusMessage = null;
    }

    private Bond? FindBond(Guid bondId)
    {
        return Session.Document.Molecules
            .SelectMany(molecule => molecule.Bonds)
            .FirstOrDefault(bond => bond.Id == bondId);
    }
}
