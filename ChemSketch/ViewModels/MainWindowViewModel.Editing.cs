using System;
using System.Collections.Generic;
using System.Linq;
using ChemSketch.Application.Commands;
using ChemSketch.Application.Commands.Atoms;
using ChemSketch.Application.Commands.Bonds;
using ChemSketch.Application.Commands.Rings;
using ChemSketch.Application.Commands.Selection;
using ChemSketch.Application.Commands.Diagram;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;
using ChemSketch.Input;

namespace ChemSketch.ViewModels;

public sealed partial class MainWindowViewModel
{
    private Molecule? copiedFragment;
    private int pasteNumber;
    private DiagramItem[] copiedMechanisms = [];
    private DiagramItem? copiedDiagram;
    private IReadOnlySet<Guid> selectedAtomIds = new HashSet<Guid>();
    public IReadOnlySet<Guid> SelectedAtomIds
    {
        get => selectedAtomIds;
        private set => SetProperty(ref selectedAtomIds, value);
    }
    private Guid? selectedDiagramItemId;
    public Guid? SelectedDiagramItemId
    {
        get => selectedDiagramItemId;
        private set => SetProperty(ref selectedDiagramItemId, value);
    }
    public DiagramItem? SelectedDiagramItem => Session.Document.DiagramItems.FirstOrDefault(item => item.Id == SelectedDiagramItemId);
    private BondStyle selectedBondStyle;
    public BondStyle SelectedBondStyle
    {
        get => selectedBondStyle;
        private set => SetProperty(ref selectedBondStyle, value);
    }
    private RingTemplate selectedRingTemplate;
    public RingTemplate SelectedRingTemplate
    {
        get => selectedRingTemplate;
        private set => SetProperty(ref selectedRingTemplate, value);
    }
    private double ringRotation;
    public double RingRotation
    {
        get => ringRotation;
        private set => SetProperty(ref ringRotation, value);
    }
    private DiagramItemKind selectedDiagramKind;
    public DiagramItemKind SelectedDiagramKind
    {
        get => selectedDiagramKind;
        private set => SetProperty(ref selectedDiagramKind, value);
    }
    public bool CanCopy => SelectedAtomId is not null || SelectedDiagramItem is not null;
    public bool CanPaste => copiedFragment is not null || copiedDiagram is not null;
    public bool CanRotateSelection => SelectedTool == CanvasTool.Select && GetRotationAtomIds().Count > 1;
    public bool CanReverseStereo => SelectedBondId is Guid id && FindBond(id)?.Style is BondStyle.SolidWedge or BondStyle.HashedWedge;

    private void ClearExtendedSelection()
    {
        SelectedAtomIds = new HashSet<Guid>();
        SelectedDiagramItemId = null;
    }

    public void SelectFragment(Guid atomId)
    {
        using var stateChange = DeferStateNotifications();
        SelectSelectionTool();
        if (FindAtom(atomId) is null)
            return;
        SelectedAtomIds = MolecularGraph.ConnectedAtoms(Session.Document, atomId);
        SelectedAtomId = atomId;
        StatusMessage = $"Đã chọn Molecule ({SelectedAtomIds.Count} Atom). Kéo để di chuyển; Ctrl/Cmd+C để sao chép.";
    }

    public void MoveFragment(Point2D delta)
    {
        using var stateChange = DeferStateNotifications();
        if (SelectedAtomIds.Count == 0 || delta == default)
            return;
        ExecuteEdit(new MoveFragmentCommand(SelectedAtomIds, delta));
    }

    public void RotateSelection(double degrees)
    {
        using var stateChange = DeferStateNotifications();
        if (!CanRotateSelection)
        {
            return;
        }
        if (!double.IsFinite(degrees))
        {
            StatusMessage = "Nhập góc xoay hợp lệ.";
            return;
        }

        degrees %= 360;
        if (degrees == 0)
        {
            return;
        }

        var atomIds = GetRotationAtomIds();
        var positions = Session.Document.Molecules.SelectMany(molecule => molecule.Atoms)
            .Where(atom => atomIds.Contains(atom.Id)).Select(atom => atom.Position);
        if (positions.Distinct().Take(2).Count() < 2)
        {
            return;
        }
        if (!ExecuteEdit(new RotateFragmentCommand(atomIds, degrees)))
        {
            return;
        }

        SelectSelectionTool();
        SelectedAtomIds = atomIds;
        SelectedAtomId = atomIds.First();
        var direction = degrees < 0 ? "trái" : "phải";
        StatusMessage = $"Đã xoay Molecule {Math.Abs(degrees):0.##}° sang {direction}.";
    }

    private HashSet<Guid> GetRotationAtomIds()
    {
        var seeds = SelectedAtomIds.ToHashSet();
        if (SelectedBond is { IsStructural: true } bond)
        {
            seeds.Add(bond.StartAtomId);
        }

        var atomIds = new HashSet<Guid>();
        foreach (var seed in seeds)
        {
            if (!atomIds.Contains(seed))
            {
                atomIds.UnionWith(MolecularGraph.ConnectedAtoms(Session.Document, seed));
            }
        }
        return atomIds;
    }

    public void CopySelection()
    {
        using var stateChange = DeferStateNotifications();
        if (SelectedDiagramItem is { } diagram)
        {
            copiedDiagram = MechanismGeometry.Resolve(Session.Document, diagram);
            copiedDiagram.StartAnchor = copiedDiagram.EndAnchor = null;
            copiedFragment = null;
            copiedMechanisms = [];
            pasteNumber = 0;
            StatusMessage = "Đã sao chép đối tượng sơ đồ; bản dán sẽ có vị trí độc lập.";
            return;
        }
        if (SelectedAtomId is not Guid id)
            return;
        if (SelectedAtomIds.Count <= 1)
            SelectFragment(id);
        copiedFragment = MolecularGraph.Copy(Session.Document, SelectedAtomIds);
        copiedDiagram = null;
        copiedMechanisms = Session.Document.AttachedMechanisms(SelectedAtomIds)
            .Select(item => MechanismGeometry.Resolve(Session.Document, item)).ToArray();
        pasteNumber = 0;
        StatusMessage = "Đã sao chép Molecule. Ctrl/Cmd+V để dán.";
    }

    public void PasteSelection()
    {
        using var stateChange = DeferStateNotifications();
        var offset = new Point2D(96 * (pasteNumber + 1), 48 * (pasteNumber + 1));
        if (copiedDiagram is { } diagram)
        {
            var copy = new DiagramItem(Guid.NewGuid(), diagram.Kind,
                MolecularGraph.Translate(diagram.Start, offset), MolecularGraph.Translate(diagram.End, offset),
                diagram.Text, diagram.AboveText, diagram.BelowText) { Bend = diagram.Bend };
            if (ExecuteEdit(new AddDiagramItemCommand(copy)))
            {
                pasteNumber++;
                SelectDiagramItem(copy.Id);
            }
            return;
        }
        if (copiedFragment is null) return;
        var command = new PasteFragmentCommand(copiedFragment, offset, copiedMechanisms);
        if (!ExecuteEdit(command))
            return;
        pasteNumber++;
        SelectSelectionTool();
        SelectedAtomIds = command.CreatedAtomIds;
        SelectedAtomId = SelectedAtomIds.FirstOrDefault();
        StatusMessage = "Đã dán Molecule. Kéo phần đã chọn để chỉnh vị trí.";
    }

    public void SelectRingTemplate(RingTemplate template)
    {
        using var stateChange = DeferStateNotifications();
        if (!Enum.IsDefined(template))
            return;
        SelectedRingTemplate = template;
        SelectedRingSize = RingTemplateCatalog.Get(template).Size ?? SelectedRingSize;
        SelectRingTool();
    }

    public void RotateRing(double degrees = 30)
    {
        using var stateChange = DeferStateNotifications();
        RingRotation = (RingRotation + degrees * Math.PI / 180) % Math.Tau;
    }

    public void SelectBondStyle(BondStyle style)
    {
        using var stateChange = DeferStateNotifications();
        if (!Enum.IsDefined(style))
            return;
        if (SelectedTool == CanvasTool.Select && SelectedBondId is Guid id)
        {
            var bond = FindBond(id)!;
            if (bond.Style != style && !ExecuteEdit(new ChangeBondStyleCommand(id, style, bond.StereoReversed)))
                return;
        }
        else if (SelectedTool != CanvasTool.Bond)
            SelectBondTool();
        SelectedBondStyle = style;
        if (style != BondStyle.Plain)
            SelectedBondKind = BondKind.Covalent;
        if (style != BondStyle.Plain)
            SelectedBondOrder = BondOrder.Single;
    }

    public void ReverseSelectedStereo()
    {
        using var stateChange = DeferStateNotifications();
        if (CanReverseStereo && SelectedBondId is Guid id && FindBond(id) is { } bond)
            ExecuteEdit(new ChangeBondStyleCommand(id, bond.Style, !bond.StereoReversed));
    }

    public void ExtendBond(Guid? startId, Guid? endId, Point2D start, Point2D end, bool keepTool)
    {
        using var stateChange = DeferStateNotifications();
        var command = new ExtendBondCommand(startId, endId, start, end, SelectedBondOrder, SelectedBondStyle, SelectedBondKind);
        if (!ExecuteEdit(command))
            return;
        PendingBondStartAtomId = null;
        if (!keepTool)
        {
            SelectSelectionTool();
            SelectBond(command.CreatedBond!.Id);
        }
        StatusMessage = "Đã thêm Bond.";
    }

    public void SelectReactionTool(DiagramItemKind? kind = null)
    {
        using var stateChange = DeferStateNotifications();
        SelectSelectionTool();
        SelectedTool = CanvasTool.Reaction;
        if (kind.HasValue)
            SelectedDiagramKind = kind.Value;
    }

    public void SelectDiagramItem(Guid? id)
    {
        using var stateChange = DeferStateNotifications();
        SelectSelectionTool();
        SelectedDiagramItemId = Session.Document.DiagramItems.Any(item => item.Id == id) ? id : null;
    }

    public void PlaceDiagramItem(Point2D start, Point2D end, bool keepTool)
    {
        using var stateChange = DeferStateNotifications();
        var item = new DiagramItem(Guid.NewGuid(), SelectedDiagramKind, start, end,
            SelectedDiagramKind == DiagramItemKind.Text ? "Văn bản" : "")
        {
            Bend = SelectedDiagramKind is DiagramItemKind.ElectronPairArrow or DiagramItemKind.SingleElectronArrow ? .35 : 0
        };
        PlaceDiagramItem(item, keepTool);
    }

    public void PlaceDiagramItem(DiagramItem item, bool keepTool)
    {
        using var stateChange = DeferStateNotifications();
        if (!ExecuteEdit(new AddDiagramItemCommand(item)))
            return;
        if (!keepTool)
            SelectDiagramItem(item.Id);
        StatusMessage = "Đã thêm đối tượng sơ đồ. Chọn để sửa, kéo để di chuyển hoặc chỉnh đầu mũi tên.";
    }

    public void EditDiagramItem(DiagramItem item)
    {
        using var stateChange = DeferStateNotifications();
        var old = Session.Document.DiagramItems.FirstOrDefault(candidate => candidate.Id == item.Id);
        if (old is null || old.Kind == item.Kind && old.Start == item.Start && old.End == item.End
            && old.Text == item.Text && old.AboveText == item.AboveText && old.BelowText == item.BelowText
            && old.Bend == item.Bend && old.StartAnchor == item.StartAnchor && old.EndAnchor == item.EndAnchor)
            return;
        ExecuteEdit(new EditDiagramItemCommand(item));
    }

    private bool ExecuteEdit(IDocumentCommand command)
    {
        try
        {
            Session.Execute(command);
            StatusMessage = null;
            return true;
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException)
        {
            StatusMessage = $"Không thực hiện được thao tác: {exception.Message}";
            return false;
        }
    }
}
