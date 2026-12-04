using System;
using System.Collections.Generic;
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
            .SelectMany(molecule => molecule.Atoms.Where(atom => molecule.IsAtomVisible(atom.Id)))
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
                if (!molecule.IsAtomVisible(bond.StartAtomId) || !molecule.IsAtomVisible(bond.EndAtomId) || molecule.NewmanAxis(bond) is not null)
                    continue;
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

    public static Ring? FindEnclosingRing(ChemicalDocument? document, Point point)
    {
        if (document is null)
        {
            return null;
        }

        foreach (var molecule in document.Molecules.Reverse())
        {
            var atomsById = molecule.Atoms.ToDictionary(atom => atom.Id);
            foreach (var ring in molecule.Rings.Reverse())
            {
                if (ring.AtomIds.Count < 3 || !ring.AtomIds.All(molecule.IsAtomVisible))
                {
                    continue;
                }

                var vertices = ring.AtomIds.Select(id => atomsById[id].Position).ToArray();
                if (IsInsidePolygon(vertices, point))
                {
                    return ring;
                }
            }
        }

        return null;
    }

    private static bool IsInsidePolygon(IReadOnlyList<Point2D> vertices, Point point)
    {
        var inside = false;
        var previous = vertices[^1];
        foreach (var current in vertices)
        {
            // Count crossings of a horizontal ray; horizontal edges do not cross it.
            if ((current.Y > point.Y) != (previous.Y > point.Y))
            {
                var crossingX = current.X + (point.Y - current.Y)
                    * (previous.X - current.X) / (previous.Y - current.Y);
                if (point.X < crossingX)
                {
                    inside = !inside;
                }
            }
            previous = current;
        }
        return inside;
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
