using ChemSketch.Application.Documents;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Application.Commands.Selection;

public sealed class RotateFragmentCommand : IDocumentCommand
{
    private readonly HashSet<Guid> atomIds;
    private readonly double degrees;

    public RotateFragmentCommand(IEnumerable<Guid> atomIds, double degrees)
    {
        this.atomIds = atomIds.ToHashSet();
        this.degrees = degrees;
    }

    public void Execute(DocumentSession session)
    {
        if (!double.IsFinite(degrees) || degrees % 360 == 0 || atomIds.Count < 2)
        {
            throw new ArgumentException("Choose a non-zero rotation and a complete structure.");
        }

        var atoms = session.Document.Molecules.SelectMany(molecule => molecule.Atoms)
            .Where(atom => atomIds.Contains(atom.Id)).ToArray();
        if (atoms.Length != atomIds.Count)
        {
            throw new InvalidOperationException("A selected atom no longer exists.");
        }

        // A rigid rotation includes every structural neighbor, preserving Bond lengths.
        if (session.Document.Molecules.SelectMany(molecule => molecule.Bonds)
            .Any(bond => bond.IsStructural && atomIds.Contains(bond.StartAtomId) != atomIds.Contains(bond.EndAtomId)))
        {
            throw new ArgumentException("Select the complete connected structure before rotating.");
        }

        var rotated = RotationGeometry.Rotate(atoms.Select(atom => atom.Position).ToArray(), degrees);
        if (atoms.Select(atom => atom.Position).SequenceEqual(rotated))
        {
            throw new ArgumentException("The selection has no spatial extent to rotate.");
        }

        for (var index = 0; index < atoms.Length; index++)
        {
            atoms[index].Position = rotated[index];
        }
    }
}
