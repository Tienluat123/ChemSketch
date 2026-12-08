using System;
using ChemSketch.Application.Commands.Atoms;
using ChemSketch.Application.Commands.Bonds;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Input;

namespace ChemSketch.ViewModels;

public sealed partial class MainWindowViewModel
{
    public Atom? SelectedAtom => SelectedAtomIds.Count == 1 && SelectedAtomId is Guid id ? FindAtom(id) : null;
    public Bond? SelectedBond => SelectedBondId is Guid id ? FindBond(id) : null;
    private BondKind selectedBondKind;
    public BondKind SelectedBondKind
    {
        get => selectedBondKind;
        private set => SetProperty(ref selectedBondKind, value);
    }

    public void SetAtomNotation(Element element, int charge, AtomNotation notation)
    {
        using var stateChange = DeferStateNotifications();
        if (SelectedAtom is not { } atom)
            return;
        if (atom.Element == element && atom.Charge == charge && atom.Notation == notation)
            return;
        ExecuteEdit(new SetAtomNotationCommand(atom.Id, charge, notation, element));
    }

    public void SetBondNotation(BondKind kind, string label, bool reversed)
    {
        using var stateChange = DeferStateNotifications();
        if (SelectedBond is not { } bond)
            return;
        if (bond.Kind == kind && bond.StereoLabel == label && bond.DirectionReversed == reversed)
            return;
        if (!ExecuteEdit(new SetBondNotationCommand(bond.Id, kind, label, reversed)))
            return;
        SelectedBondKind = kind;
        SelectedBondOrder = bond.Order;
        SelectedBondStyle = bond.Style;
    }

    public void SelectBondKind(BondKind kind)
    {
        using var stateChange = DeferStateNotifications();
        if (!Enum.IsDefined(kind))
            return;
        if (SelectedBond is { } bond)
            SetBondNotation(kind, bond.StereoLabel, bond.DirectionReversed);
        else
        {
            if (SelectedTool != CanvasTool.Bond)
                SelectBondTool();
            SelectedBondKind = kind;
            if (kind != BondKind.Covalent)
            {
                SelectedBondStyle = BondStyle.Plain;
                SelectedBondOrder = BondOrder.Single;
            }
        }
    }
}
