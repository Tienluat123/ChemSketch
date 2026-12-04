using System;
using System.Linq;
using System.Threading.Tasks;
using ChemSketch.Application.Commands;
using ChemSketch.Application.Commands.Atoms;
using ChemSketch.Application.Commands.Bonds;
using ChemSketch.Application.Commands.Rings;
using ChemSketch.Application.Commands.Selection;
using ChemSketch.Application.Commands.Diagram;
using ChemSketch.Application.Documents;
using ChemSketch.Application.Persistence;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;
using ChemSketch.Input;

namespace ChemSketch.ViewModels;

public sealed partial class MainWindowViewModel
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
            new ChemicalDocument(Guid.NewGuid(), "Bản vẽ chưa đặt tên"));
    }

    public DocumentSession Session
    {
        get; private set;
    }
    public Element SelectedElement { get; private set; } = Element.Carbon;
    public BondOrder SelectedBondOrder { get; private set; } = BondOrder.Single;
    public int SelectedRingSize { get; private set; } = RingGeometry.DefaultSize;
    public CanvasTool SelectedTool { get; private set; } = CanvasTool.Select;
    public Guid? SelectedAtomId
    {
        get; private set;
    }
    public Guid? SelectedBondId
    {
        get; private set;
    }
    public Guid? PendingBondStartAtomId
    {
        get; private set;
    }
    public string? StatusMessage
    {
        get; private set;
    }
    public bool IsSaving
    {
        get; private set;
    }
    public bool IsOpening
    {
        get; private set;
    }
    public bool CanUndo => Session.CanUndo;
    public bool CanRedo => Session.CanRedo;
    public bool CanDeleteSelection => SelectedTool == CanvasTool.Select && (SelectedAtomId is not null || SelectedBondId is not null || SelectedDiagramItemId is not null);
    public string ActiveElementSymbol => SelectedTool == CanvasTool.Select && SelectedAtomId is Guid atomId
        ? FindAtom(atomId)?.Element.Symbol ?? SelectedElement.Symbol
        : SelectedElement.Symbol;
    public bool CanChangeCarbonLabel => FindSelectedCarbon() is { Charge: 0 };
    public bool IsCarbonLabelShown => FindSelectedCarbon() is { } atom && (atom.ShowCarbonLabel || atom.Charge != 0);
    public int AtomCount => Session.Document.Molecules.Sum(molecule => molecule.Atoms.Count);
    public int BondCount => Session.Document.Molecules.Sum(molecule => molecule.Bonds.Count);

    public void SelectElement(Element element)
    {
        SelectedElement = element;
        if (SelectedTool == CanvasTool.Select && SelectedAtomIds.Count <= 1 && SelectedAtomId is Guid atomId)
        {
            ChangeAtomElement(atomId, element);
            return;
        }

        SelectAtomTool();
    }

    public void SelectAtomTool()
    {
        ClearExtendedSelection();
        SelectedTool = CanvasTool.Atom;
        SelectedAtomId = null;
        SelectedBondId = null;
        PendingBondStartAtomId = null;
        StatusMessage = null;
    }

    public void SelectBondTool()
    {
        ClearExtendedSelection();
        SelectedTool = CanvasTool.Bond;
        SelectedAtomId = null;
        SelectedBondId = null;
        PendingBondStartAtomId = null;
        StatusMessage = null;
    }

    public void SelectRingTool()
    {
        ClearExtendedSelection();
        SelectedTool = CanvasTool.Ring;
        SelectedAtomId = null;
        SelectedBondId = null;
        PendingBondStartAtomId = null;
        StatusMessage = null;
    }

    public void SelectRingSize(int ringSize)
    {
        RingGeometry.ValidateSize(ringSize);
        SelectedRingSize = RingTemplateCatalog.Get(SelectedRingTemplate).Size ?? ringSize;
        SelectRingTool();
    }

    public void SelectBondOrder(BondOrder order)
    {
        if (order is not (BondOrder.Single or BondOrder.Double or BondOrder.Triple or BondOrder.Aromatic))
        {
            throw new ArgumentOutOfRangeException(nameof(order), "Chọn Single, Double, Triple hoặc Aromatic.");
        }

        StatusMessage = null;
        if (order != BondOrder.Single)
        {
            SelectedBondStyle = BondStyle.Plain;
            SelectedBondKind = BondKind.Covalent;
        }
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
                StatusMessage = $"Không thực hiện được thao tác: {exception.Message}";
            }

            return;
        }

        SelectedBondOrder = order;
        if (SelectedTool != CanvasTool.Bond)
        {
            SelectBondTool();
        }
    }

    public void SelectSelectionTool()
    {
        ClearExtendedSelection();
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

        ClearExtendedSelection();
        SelectedBondId = null;
        SelectedAtomId = atomId is Guid selectedId
            && Session.Document.Molecules.Any(molecule => molecule.ContainsAtom(selectedId))
                ? selectedId
                : null;
        SelectedAtomIds = SelectedAtomId is Guid chosen ? new System.Collections.Generic.HashSet<Guid> { chosen } : new System.Collections.Generic.HashSet<Guid>();
        StatusMessage = null;
    }

    public void SelectBond(Guid? bondId)
    {
        if (SelectedTool != CanvasTool.Select)
        {
            return;
        }

        ClearExtendedSelection();
        var bond = bondId is Guid selectedId ? FindBond(selectedId) : null;
        SelectedAtomId = null;
        SelectedBondId = bond?.Id;
        if (bond is not null)
        {
            SelectedBondOrder = bond.Order;
            SelectedBondStyle = bond.Style;
            SelectedBondKind = bond.Kind;
        }

        StatusMessage = null;
    }

    public void SetSelectedCarbonLabelVisibility(bool showLabel)
    {
        var atom = FindSelectedCarbon();
        if (atom is null || atom.Charge != 0)
        {
            return;
        }

        StatusMessage = null;
        if (atom.ShowCarbonLabel == showLabel)
        {
            return;
        }

        try
        {
            Session.Execute(new SetCarbonLabelVisibilityCommand(atom.Id, showLabel));
        }
        catch (InvalidOperationException exception)
        {
            StatusMessage = $"Không thực hiện được thao tác: {exception.Message}";
        }
    }

    public void ReplaceAtomElement(Guid atomId, bool keepTool = false)
    {
        if (SelectedTool == CanvasTool.Atom && ChangeAtomElement(atomId, SelectedElement) && !keepTool)
        {
            var message = StatusMessage;
            SelectSelectionTool();
            SelectAtom(atomId);
            StatusMessage = message;
        }
    }

    private bool ChangeAtomElement(Guid atomId, Element element)
    {
        if (FindAtom(atomId)?.Element == element)
        {
            StatusMessage = $"Atom đã là {element.Symbol}.";
            return true;
        }

        try
        {
            Session.Execute(new ChangeAtomElementCommand(atomId, element));
            StatusMessage = $"Đã đổi Atom thành {element.Symbol}.";
            return true;
        }
        catch (InvalidOperationException exception)
        {
            StatusMessage = $"Không thực hiện được thao tác: {exception.Message}";
            return false;
        }
    }

    public void PlaceAtom(Point2D position)
    {
        StatusMessage = null;
        var command = new AddAtomCommand(SelectedElement, position);
        Session.Execute(command);
    }

    public void PlaceRing(RingPlacement placement)
    {
        if (SelectedTool != CanvasTool.Ring)
        {
            return;
        }

        StatusMessage = null;
        try
        {
            IDocumentCommand command;
            if (placement.AtomId is Guid atomId)
            {
                command = new AddRingOnAtomCommand(atomId, placement.PointerPosition, SelectedRingSize, placement.Template, placement.Rotation);
            }
            else if (placement.BondId is Guid bondId)
            {
                command = new AddRingOnBondCommand(bondId, placement.PointerPosition, SelectedRingSize, placement.Template);
            }
            else
            {
                command = new AddRingCommand(placement.PointerPosition, SelectedRingSize, placement.Template, placement.Rotation);
            }

            Session.Execute(command);
            if (!placement.KeepTool)
            {
                SelectSelectionTool();
            }

            StatusMessage = "Đã thêm Ring.";
        }
        catch (InvalidOperationException exception)
        {
            StatusMessage = $"Không thực hiện được thao tác: {exception.Message}";
        }
        catch (ArgumentException exception)
        {
            StatusMessage = $"Không thực hiện được thao tác: {exception.Message}";
        }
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
            StatusMessage = $"Không thực hiện được thao tác: {exception.Message}";
        }
    }

    public void DeleteSelection()
    {
        if (SelectedTool != CanvasTool.Select)
        {
            return;
        }

        IDocumentCommand command;
        if (SelectedDiagramItemId is Guid itemId)
        {
            command = new DeleteDiagramItemCommand(itemId);
        }
        else if (SelectedAtomIds.Count > 1)
        {
            command = new DeleteFragmentCommand(SelectedAtomIds);
        }
        else if (SelectedAtomId is Guid atomId)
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
            StatusMessage = $"Không thực hiện được thao tác: {exception.Message}";
        }
        finally
        {
            ClearExtendedSelection();
            SelectedAtomId = null;
            SelectedBondId = null;
            PendingBondStartAtomId = null;
        }
    }

    public void SelectAtomForBond(Guid atomId, bool keepTool = false)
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

        var command = new ExtendBondCommand(PendingBondStartAtomId.Value, atomId, default, default, SelectedBondOrder, SelectedBondStyle, SelectedBondKind);
        try
        {
            Session.Execute(command);
            if (!keepTool)
            {
                SelectSelectionTool();
                SelectBond(command.CreatedBond?.Id);
            }

            StatusMessage = "Đã thêm Bond.";
        }
        catch (InvalidOperationException exception)
        {
            StatusMessage = $"Không thực hiện được thao tác: {exception.Message}";
        }
        finally
        {
            PendingBondStartAtomId = null;
        }
    }

    public string? CurrentFilePath { get; private set; }

    public async Task<bool> SaveAsync(string filePath)
    {
        if (IsSaving || IsOpening)
        {
            return false;
        }

        IsSaving = true;
        StatusMessage = null;
        try
        {
            await documentSaver.SaveAsync(Session, filePath);
            CurrentFilePath = System.IO.Path.GetFullPath(filePath);
            StatusMessage = Session.IsDirty
                ? "Đã lưu. Các thay đổi phát sinh trong lúc lưu vẫn chưa được lưu."
                : "Đã lưu.";
            return true;
        }
        catch (Exception exception)
        {
            ReportSaveFailure(exception.Message);
            return false;
        }
        finally
        {
            IsSaving = false;
        }
    }

    public void ReportSaveFailure(string message)
    {
        StatusMessage = $"Không lưu được: {message}";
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

    public void OpenDocument(ChemicalDocument document, string? filePath = null, bool recovered = false)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (IsSaving || IsOpening)
        {
            throw new InvalidOperationException("Chờ thao tác với tệp hiện tại hoàn tất.");
        }

        Session = new DocumentSession(document);
        CurrentFilePath = filePath;
        if (recovered)
            Session.MarkRecovered();
        SelectSelectionTool();
        StatusMessage = "Đã mở.";
    }

    public void ReportOpenFailure(string message)
    {
        StatusMessage = $"Không mở được: {message}";
    }

    public void Undo()
    {
        ClearExtendedSelection();
        Session.Undo();
        SelectedAtomId = null;
        SelectedBondId = null;
        PendingBondStartAtomId = null;
        StatusMessage = null;
    }

    public void Redo()
    {
        ClearExtendedSelection();
        Session.Redo();
        SelectedAtomId = null;
        SelectedBondId = null;
        PendingBondStartAtomId = null;
        StatusMessage = null;
    }

    private Atom? FindSelectedCarbon()
    {
        if (SelectedTool != CanvasTool.Select || SelectedAtomIds.Count > 1 || SelectedAtomId is not Guid atomId)
        {
            return null;
        }

        var atom = FindAtom(atomId);
        return atom?.Element.Symbol == "C" ? atom : null;
    }

    private Atom? FindAtom(Guid atomId) => Session.Document.Molecules
        .SelectMany(molecule => molecule.Atoms).FirstOrDefault(atom => atom.Id == atomId);

    private Bond? FindBond(Guid bondId)
    {
        return Session.Document.Molecules
            .SelectMany(molecule => molecule.Bonds)
            .FirstOrDefault(bond => bond.Id == bondId);
    }
}
