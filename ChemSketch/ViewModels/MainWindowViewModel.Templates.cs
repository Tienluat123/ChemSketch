using System;
using System.Collections.Generic;
using System.Linq;
using ChemSketch.Application.Commands.Groups;
using ChemSketch.Application.Commands.Projections;
using ChemSketch.Application.Commands.Rings;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;
using ChemSketch.Input;

namespace ChemSketch.ViewModels;

public sealed partial class MainWindowViewModel
{
    private FunctionalGroupKind selectedFunctionalGroup;
    public FunctionalGroupKind SelectedFunctionalGroup
    {
        get => selectedFunctionalGroup;
        private set => SetProperty(ref selectedFunctionalGroup, value);
    }
    private ProjectionKind selectedProjection;
    public ProjectionKind SelectedProjection
    {
        get => selectedProjection;
        private set => SetProperty(ref selectedProjection, value);
    }
    public ChemicalGroup? SelectedChemicalGroup => Session.Document.Molecules.SelectMany(molecule => molecule.Groups).FirstOrDefault(group => SelectedAtomId is Guid id && group.AtomIds.Contains(id));
    public ChemicalBracket? SelectedBracket => Session.Document.Molecules.SelectMany(molecule => molecule.Brackets)
        .OrderBy(bracket => bracket.AtomIds.Count)
        .FirstOrDefault(bracket => SelectedAtomIds.SetEquals(bracket.AtomIds)
            || SelectedAtomIds.Count == 1 && SelectedAtomId is Guid id && bracket.AtomIds.Contains(id));
    public Ring? SelectedChair => Session.Document.Molecules.SelectMany(molecule => molecule.Rings).FirstOrDefault(ring => ChairGeometry.IsChair(ring.Template)
        && (SelectedAtomId is Guid atomId && ring.AtomIds.Contains(atomId) || SelectedBond is { } bond && ring.AtomIds.Contains(bond.StartAtomId) != ring.AtomIds.Contains(bond.EndAtomId)));

    public void SelectGroupTool(FunctionalGroupKind? kind = null)
    {
        using var stateChange = DeferStateNotifications();
        SelectSelectionTool();
        if (kind.HasValue)
            SelectedFunctionalGroup = kind.Value;
        SelectedTool = CanvasTool.Group;
    }
    public void SelectProjectionTool(ProjectionKind? kind = null)
    {
        using var stateChange = DeferStateNotifications();
        SelectSelectionTool();
        if (kind.HasValue)
            SelectedProjection = kind.Value;
        SelectedTool = CanvasTool.Projection;
    }

    public void PlaceFunctionalGroup(Point2D position, Guid? parentId, bool keepTool)
    {
        using var stateChange = DeferStateNotifications();
        var command = new AddFunctionalGroupCommand(SelectedFunctionalGroup, position, parentId);
        if (!ExecuteEdit(command))
            return;
        if (!keepTool)
        {
            SelectSelectionTool();
            SelectAtom(command.AnchorId);
        }
    }
    public void PlaceProjection(Point2D position, bool keepTool)
    {
        using var stateChange = DeferStateNotifications();
        var command = new AddProjectionCommand(SelectedProjection, position, RingRotation);
        if (!ExecuteEdit(command))
            return;
        if (!keepTool)
        {
            SelectSelectionTool();
            SelectAtoms(command.CreatedAtomIds);
        }
    }
    public void SetGroupExpanded(bool expanded)
    {
        using var stateChange = DeferStateNotifications();
        if (SelectedChemicalGroup is { } group)
            ExecuteEdit(new SetGroupExpandedCommand(group.Id, expanded));
    }

    public void SetBracket(BracketKind kind, string repeat, int charge, bool remove = false)
    {
        using var stateChange = DeferStateNotifications();
        if (SelectedAtomIds.Count == 0)
            return;
        var existing = SelectedBracket;
        var bracket = new ChemicalBracket(existing?.Id ?? Guid.NewGuid(), existing?.AtomIds ?? SelectedAtomIds.ToArray(), kind, repeat, charge);
        ExecuteEdit(new SetBracketCommand(bracket, remove));
    }
    public void FlipChair()
    {
        using var stateChange = DeferStateNotifications();
        if (SelectedChair is { } ring)
            ExecuteEdit(new FlipChairCommand(ring.Id));
    }

    public void SetChairFace(RingFace face)
    {
        using var stateChange = DeferStateNotifications();
        if (SelectedChair is not { } ring || SelectedBond is not { } bond)
            return;
        var anchor = ring.AtomIds.Contains(bond.StartAtomId) ? bond.StartAtomId : bond.EndAtomId;
        ExecuteEdit(new SetChairSubstituentCommand(new RingSubstituent(bond.Id, ring.Id, anchor, face)));
    }

    public void SelectAtoms(IEnumerable<Guid> atomIds)
    {
        using var stateChange = DeferStateNotifications();
        var expanded = new HashSet<Guid>();
        foreach (var id in atomIds)
        {
            var molecule = Session.Document.Molecules.FirstOrDefault(candidate => candidate.ContainsAtom(id));
            if (molecule is not null)
                expanded.UnionWith(molecule.CoupledAtoms(id));
        }
        SelectSelectionTool();
        SelectedAtomIds = expanded;
        SelectedAtomId = expanded.Count == 0 ? null : expanded.First();
    }
    public void ToggleAtom(Guid atomId)
    {
        using var stateChange = DeferStateNotifications();
        var ids = SelectedAtomIds.ToHashSet();
        var molecule = Session.Document.Molecules.First(candidate => candidate.ContainsAtom(atomId));
        var members = molecule.CoupledAtoms(atomId);
        if (members.All(ids.Contains))
            ids.ExceptWith(members);
        else
            ids.UnionWith(members);
        SelectAtoms(ids);
    }
}
