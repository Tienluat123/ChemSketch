using System;
using System.Linq;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Controls.Help;

/// <summary>Independent illustration graphs. These never enter the user's document or history.</summary>
public static class ChemistryHelpExamples
{
    public static ChemicalDocument Document(Molecule molecule)
    {
        var document = new ChemicalDocument(Guid.NewGuid(), "Minh họa");
        document.AddMolecule(molecule);
        return document;
    }

    public static ChemicalDocument Bond(BondStyle style = BondStyle.Plain, BondOrder order = BondOrder.Single, BondKind kind = BondKind.Covalent)
    {
        var molecule = new Molecule();
        if (kind == BondKind.Hydrogen)
        {
            var oxygen = molecule.AddAtom(Element.Oxygen, new(-40, 20));
            var hydrogen = molecule.AddAtom(Element.Hydrogen, new(20, 0));
            var acceptor = molecule.AddAtom(Element.Oxygen, new(120, 0));
            molecule.AddBond(oxygen.Id, hydrogen.Id);
            molecule.AddBond(hydrogen.Id, acceptor.Id).Kind = BondKind.Hydrogen;
            return Document(molecule);
        }
        var start = molecule.AddAtom(kind == BondKind.Coordinate ? Element.Nitrogen : Element.Carbon, new(0, 0));
        var end = molecule.AddAtom(kind == BondKind.Coordinate ? ElementCatalog.Find("B")!.Value : Element.Carbon, new(110, 0));
        start.ShowCarbonLabel = end.ShowCarbonLabel = true;
        if (kind == BondKind.Coordinate)
        {
            start.Notation = new AtomNotation { HydrogenCount = 3, LonePairCount = 0 };
            end.Notation = new AtomNotation { HydrogenCount = 3 };
        }
        var bond = molecule.AddBond(start.Id, end.Id, order);
        bond.Style = style;
        bond.Kind = kind;
        return Document(molecule);
    }

    public static Molecule RingMolecule(RingTemplate template)
    {
        var size = RingTemplateCatalog.Get(template).Size ?? 6;
        var points = RingTemplateGeometry.Create(default, size, template);
        var molecule = new Molecule();
        var atoms = points.Select(point => molecule.AddAtom(Element.Carbon, point)).ToArray();
        for (var index = 0; index < size; index++)
        {
            var order = template == RingTemplate.Aromatic ? BondOrder.Aromatic
                : template == RingTemplate.Benzene && index % 2 == 0 ? BondOrder.Double : BondOrder.Single;
            molecule.AddBond(atoms[index].Id, atoms[(index + 1) % size].Id, order).Style = RingTemplateCatalog.EdgeStyle(template, index);
        }
        molecule.AddRing(new Ring(Guid.NewGuid(), template, atoms.Select(atom => atom.Id)));
        if (template == RingTemplate.Norbornane)
        {
            var bridge = molecule.AddAtom(Element.Carbon, RingTemplateGeometry.BridgePosition(points));
            molecule.AddBond(atoms[0].Id, bridge.Id).Style = BondStyle.Bold;
            molecule.AddBond(bridge.Id, atoms[3].Id).Style = BondStyle.Bold;
        }
        return molecule;
    }

    public static ChemicalDocument Chair(bool axial)
    {
        var molecule = RingMolecule(RingTemplate.Chair);
        var anchor = molecule.Atoms[1];
        var face = axial ? RingFace.Up : RingFace.Down;
        var offset = ChairGeometry.SubstituentVector(RingTemplate.Chair, 1, face);
        var tip = new Atom(Guid.NewGuid(), Element.Carbon, new(anchor.Position.X + offset.X, anchor.Position.Y + offset.Y),
            notation: new AtomNotation { LabelKind = AtomLabelKind.Query, QueryLabel = "R" });
        molecule.AddAtom(tip);
        molecule.AddBond(anchor.Id, tip.Id);
        return Document(molecule);
    }

    public static ChemicalDocument Group(FunctionalGroupKind kind)
    {
        var molecule = FunctionalGroupFactory.Create(kind, default);
        foreach (var group in molecule.Groups.ToArray())
            molecule.SetGroup(group with { Collapsed = false });
        return Document(molecule);
    }

    public static ChemicalDocument Atom(Element element, AtomNotation notation, int charge = 0)
    {
        var molecule = new Molecule();
        molecule.AddAtom(new Atom(Guid.NewGuid(), element, default, charge, notation: notation) { ShowCarbonLabel = true });
        return Document(molecule);
    }

    public static ChemicalDocument BondConfiguration(string label)
    {
        var molecule = new Molecule();
        var start = molecule.AddAtom(Element.Carbon, new(0, 0));
        var end = molecule.AddAtom(Element.Carbon, new(100, 0));
        var bond = molecule.AddBond(start.Id, end.Id, BondOrder.Double);
        bond.StereoLabel = label;
        var first = molecule.AddAtom(Element.Chlorine, new(-40, -60));
        var second = molecule.AddAtom(Element.Chlorine, new(140, label is "Z" or "cis" ? -60 : 60));
        molecule.AddBond(start.Id, first.Id);
        molecule.AddBond(end.Id, second.Id);
        return Document(molecule);
    }
}
