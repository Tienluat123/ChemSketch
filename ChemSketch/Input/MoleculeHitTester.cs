using System;
using System.Linq;
using Avalonia;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Input;

public static class MoleculeHitTester
{
    private const double AtomHitRadius = 24;
    private const double BondHitRadius = 10;

    public static Atom? FindAtom(ChemicalDocument? document, Point point)
    {
        return document?.Molecules
            .SelectMany(molecule => molecule.Atoms)
            .OrderBy(atom => DistanceSquared(atom.Position, point))
            .FirstOrDefault(atom => DistanceSquared(atom.Position, point) <= AtomHitRadius * AtomHitRadius);
    }

    public static Bond? FindBond(ChemicalDocument? document, Point point)
    {
        if (document is null)
        {
            return null;
        }

        Bond? closestBond = null;
        var closestDistance = BondHitRadius * BondHitRadius;
        foreach (var molecule in document.Molecules)
        {
            var atomsById = molecule.Atoms.ToDictionary(atom => atom.Id);
            foreach (var bond in molecule.Bonds)
            {
                if (!atomsById.TryGetValue(bond.StartAtomId, out var start)
                    || !atomsById.TryGetValue(bond.EndAtomId, out var end))
                {
                    continue;
                }

                var distance = DistanceToSegmentSquared(start.Position, end.Position, point);
                if (distance <= closestDistance)
                {
                    closestDistance = distance;
                    closestBond = bond;
                }
            }
        }

        return closestBond;
    }

    private static double DistanceToSegmentSquared(Point2D start, Point2D end, Point point)
    {
        var deltaX = end.X - start.X;
        var deltaY = end.Y - start.Y;
        var lengthSquared = deltaX * deltaX + deltaY * deltaY;
        if (lengthSquared < 0.000001)
        {
            return double.PositiveInfinity;
        }

        var projection = ((point.X - start.X) * deltaX + (point.Y - start.Y) * deltaY) / lengthSquared;
        var fraction = Math.Clamp(projection, 0, 1);
        var closestPoint = new Point2D(start.X + fraction * deltaX, start.Y + fraction * deltaY);
        return DistanceSquared(closestPoint, point);
    }

    private static double DistanceSquared(Point2D position, Point point)
    {
        var deltaX = position.X - point.X;
        var deltaY = position.Y - point.Y;
        return deltaX * deltaX + deltaY * deltaY;
    }
}
