using System.Text.Json;
using System.Text.RegularExpressions;
using ChemSketch.Application.Documents;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Infrastructure.Lookup;

public static class PubChemStructureParser
{
    public static ResolvedStructure Parse(string json)
    {
        using var parsed = JsonDocument.Parse(json);
        var compounds = parsed.RootElement.GetProperty("PC_Compounds");
        if (compounds.GetArrayLength() != 1)
            throw new InvalidDataException("Tên này có nhiều bản ghi. Hãy nhập CID cụ thể từ PubChem.");
        var compound = compounds[0];
        var cid = compound.GetProperty("id").GetProperty("id").GetProperty("cid").GetInt32();
        var sourceAtoms = compound.GetProperty("atoms");
        var ids = sourceAtoms.GetProperty("aid").EnumerateArray().Select(value => value.GetInt32()).ToArray();
        var elements = sourceAtoms.GetProperty("element").EnumerateArray().Select(value => value.GetInt32()).ToArray();
        if (ids.Length is 0 or > 500 || ids.Length != elements.Length || ids.Distinct().Count() != ids.Length)
            throw new InvalidDataException("Bản ghi không có cấu trúc hỗ trợ (tối đa 500 Atom).");
        if (sourceAtoms.TryGetProperty("radical", out var radicals) && radicals.GetArrayLength() > 0)
            throw new InvalidDataException("Bản ghi có radical chưa được hỗ trợ nhập tự động.");
        var coordinates = compound.GetProperty("coords")[0];
        var conformer = coordinates.GetProperty("conformers")[0];
        var coordinateIds = coordinates.GetProperty("aid").EnumerateArray().Select(value => value.GetInt32()).ToArray();
        var x = conformer.GetProperty("x").EnumerateArray().Select(value => value.GetDouble()).ToArray();
        var y = conformer.GetProperty("y").EnumerateArray().Select(value => value.GetDouble()).ToArray();
        if (coordinateIds.Length != x.Length || x.Length != y.Length || coordinateIds.Length != ids.Length || coordinateIds.Distinct().Count() != ids.Length)
            throw new InvalidDataException("Tọa độ PubChem không đầy đủ.");
        var positions = coordinateIds.Select((id, i) => (id, point: new Point2D(x[i], -y[i]))).ToDictionary(pair => pair.id, pair => pair.point);
        if (positions.Values.Any(point => !double.IsFinite(point.X + point.Y)))
            throw new InvalidDataException("Tọa độ không hợp lệ.");
        var molecule = new Molecule();
        var atoms = new Dictionary<int, Atom>();
        var charges = ReadValues(sourceAtoms, "charge");
        var isotopes = ReadValues(sourceAtoms, "isotope");
        for (var i = 0; i < ids.Length; i++)
        {
            var element = ElementCatalog.All.FirstOrDefault(element => element.AtomicNumber == elements[i]);
            if (element.AtomicNumber == 0 || !positions.TryGetValue(ids[i], out var position))
                throw new InvalidDataException("Bản ghi chứa nguyên tố hoặc điểm nối chưa được hỗ trợ.");
            var atom = new Atom(Guid.NewGuid(), element, position, charges.GetValueOrDefault(ids[i]),
                notation: new AtomNotation { IsotopeMass = isotopes.TryGetValue(ids[i], out var mass) ? mass : null });
            molecule.AddAtom(atom); atoms.Add(ids[i], atom);
        }
        var sourceEdges = new Dictionary<(int, int), Bond>();
        if (compound.TryGetProperty("bonds", out var bonds))
        {
            var first = bonds.GetProperty("aid1").EnumerateArray().Select(value => value.GetInt32()).ToArray();
            var second = bonds.GetProperty("aid2").EnumerateArray().Select(value => value.GetInt32()).ToArray();
            var orders = bonds.GetProperty("order").EnumerateArray().Select(value => value.GetInt32()).ToArray();
            if (first.Length > 1000 || first.Length != second.Length || first.Length != orders.Length)
                throw new InvalidDataException("Danh sách Bond không hợp lệ.");
            for (var i = 0; i < first.Length; i++)
            {
                if (orders[i] is < 1 or > 3 || !atoms.ContainsKey(first[i]) || !atoms.ContainsKey(second[i]))
                    throw new InvalidDataException("Bản ghi có loại Bond chưa được hỗ trợ.");
                var bond = molecule.AddBond(atoms[first[i]].Id, atoms[second[i]].Id, (BondOrder)orders[i]);
                sourceEdges.Add((first[i], second[i]), bond);
            }
        }
        if (conformer.TryGetProperty("style", out var style))
        {
            var first = style.GetProperty("aid1").EnumerateArray().Select(value => value.GetInt32()).ToArray();
            var second = style.GetProperty("aid2").EnumerateArray().Select(value => value.GetInt32()).ToArray();
            var annotations = style.GetProperty("annotation").EnumerateArray().Select(value => value.GetInt32()).ToArray();
            if (first.Length != second.Length || first.Length != annotations.Length)
                throw new InvalidDataException("Ký hiệu Bond không đầy đủ.");
            for (var i = 0; i < first.Length; i++)
            {
                var reversed = !sourceEdges.TryGetValue((first[i], second[i]), out var bond);
                if (reversed && !sourceEdges.TryGetValue((second[i], first[i]), out bond))
                    throw new InvalidDataException("Ký hiệu không khớp Bond.");
                var annotation = annotations[i];
                if (annotation is 8 or 9) continue; // Preserve the source's Kekulé Bond orders.
                if (bond!.Order != BondOrder.Single || annotation is not (3 or 5 or 6 or 7 or 10))
                    throw new InvalidDataException("Bản ghi có ký hiệu lập thể chưa được hỗ trợ; không nhập để tránh sai cấu trúc.");
                if (annotation == 7) { bond.Kind = BondKind.Coordinate; bond.DirectionReversed = reversed; }
                else { bond.Style = annotation switch { 3 => BondStyle.Wavy, 5 => BondStyle.SolidWedge, 6 => BondStyle.HashedWedge, _ => BondStyle.Bold }; bond.StereoReversed = reversed; }
            }
        }
        var props = compound.GetProperty("props").EnumerateArray().ToArray();
        string Property(string label, string? name = null) => props.Where(p => p.GetProperty("urn").GetProperty("label").GetString() == label
            && (name is null || p.GetProperty("urn").TryGetProperty("name", out var n) && n.GetString() == name))
            .Select(p => p.GetProperty("value").TryGetProperty("sval", out var v) ? v.GetString() : null).FirstOrDefault(value => value is not null) ?? "";
        var formula = Property("Molecular Formula");
        var preferred = Property("IUPAC Name", "Preferred");
        if (preferred.Length == 0) preferred = Property("IUPAC Name");
        if (preferred.Length == 0) preferred = "PubChem CID " + cid;
        if (!FormulaMatches(molecule, formula))
            throw new InvalidDataException("Công thức tính từ cấu trúc chưa khớp PubChem. Chất này cần xử lý H/hóa trị riêng trước khi nhập.");
        // PubChem includes explicit H coordinates. Keep isotopes/stereo H, normalize ordinary H
        // to the editor's implicit-H representation, and verify that no composition was lost.
        foreach (var hydrogen in molecule.Atoms.Where(atom => atom.Element == Element.Hydrogen
            && atom.Charge == 0 && atom.Notation.IsotopeMass is null).ToArray())
        {
            var attached = molecule.Bonds.Where(bond => bond.StartAtomId == hydrogen.Id || bond.EndAtomId == hydrogen.Id).ToArray();
            if (attached.Length != 1 || attached[0].Order != BondOrder.Single || attached[0].Style != BondStyle.Plain)
                continue;
            var otherId = attached[0].StartAtomId == hydrogen.Id ? attached[0].EndAtomId : attached[0].StartAtomId;
            var other = molecule.Atoms.First(atom => atom.Id == otherId);
            if (other.Element.Symbol is "C" or "N" or "O" or "S" or "P" or "B" or "Si" or "F" or "Cl" or "Br" or "I")
                molecule.RemoveAtom(hydrogen.Id);
        }
        if (!FormulaMatches(molecule, formula))
            throw new InvalidDataException("Chất này cần giữ H tường minh riêng; chưa hỗ trợ nhập tự động.");
        foreach (var atom in molecule.Atoms.Where(atom => atom.Element == Element.Carbon
            && !molecule.Bonds.Any(bond => bond.StartAtomId == atom.Id || bond.EndAtomId == atom.Id)))
            atom.ShowCarbonLabel = true;
        var lengths = molecule.Bonds.Select(bond =>
        {
            var a = molecule.Atoms.First(atom => atom.Id == bond.StartAtomId).Position;
            var b = molecule.Atoms.First(atom => atom.Id == bond.EndAtomId).Position;
            return Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));
        }).Where(length => length > .0001).ToArray();
        var scale = lengths.Length == 0 ? 72 : 72 / lengths.Average();
        var cx = molecule.Atoms.Average(atom => atom.Position.X); var cy = molecule.Atoms.Average(atom => atom.Position.Y);
        foreach (var atom in molecule.Atoms) atom.Position = new((atom.Position.X - cx) * scale, (atom.Position.Y - cy) * scale);
        AddCycles(molecule);
        molecule.AddOrigin(new StructureOrigin(Guid.NewGuid(), cid, preferred, formula, DateTimeOffset.UtcNow, molecule.Atoms.Select(atom => atom.Id).ToArray()));
        return new(cid, preferred, formula, molecule);
    }

    private static Dictionary<int, int> ReadValues(JsonElement atoms, string name) => atoms.TryGetProperty(name, out var values)
        ? values.EnumerateArray().ToDictionary(value => value.GetProperty("aid").GetInt32(), value => value.GetProperty("value").GetInt32()) : new();

    public static bool FormulaMatches(Molecule molecule, string formula)
    {
        var charged = Regex.Match(formula, "^(?<body>(?:[A-Z][a-z]?[0-9]*)+)(?<charge>[+-][0-9]*)?$");
        if (!charged.Success) return false;
        var chargeText = charged.Groups["charge"].Value;
        var charge = chargeText.Length == 0 ? 0 : (chargeText[0] == '+' ? 1 : -1) * (chargeText.Length == 1 ? 1 : int.Parse(chargeText[1..]));
        if (molecule.Atoms.Sum(atom => atom.Charge) != charge) return false;
        formula = charged.Groups["body"].Value;
        var expected = new Dictionary<string, int>();
        var matches = Regex.Matches(formula, "([A-Z][a-z]?)([0-9]*)");
        if (string.Concat(matches.Select(match => match.Value)) != formula) return false;
        foreach (Match match in matches) expected[match.Groups[1].Value] = expected.GetValueOrDefault(match.Groups[1].Value) + (match.Groups[2].Length == 0 ? 1 : int.Parse(match.Groups[2].Value));
        var actual = new Dictionary<string, int>();
        foreach (var atom in molecule.Atoms)
        {
            actual[atom.Element.Symbol] = actual.GetValueOrDefault(atom.Element.Symbol) + 1;
            var hydrogen = HydrogenCalculator.Count(molecule, atom);
            if (hydrogen > 0) actual["H"] = actual.GetValueOrDefault("H") + hydrogen;
        }
        return expected.Count == actual.Count && expected.All(pair => actual.GetValueOrDefault(pair.Key) == pair.Value);
    }

    private static void AddCycles(Molecule molecule)
    {
        var found = new HashSet<string>();
        foreach (var excluded in molecule.Bonds.Where(bond => bond.IsStructural))
        {
            var queue = new Queue<Guid>(); queue.Enqueue(excluded.StartAtomId);
            var parents = new Dictionary<Guid, Guid> { [excluded.StartAtomId] = Guid.Empty };
            while (queue.TryDequeue(out var current) && !parents.ContainsKey(excluded.EndAtomId))
                foreach (var bond in molecule.Bonds.Where(bond => bond.IsStructural && bond.Id != excluded.Id && (bond.StartAtomId == current || bond.EndAtomId == current)))
                {
                    var next = bond.StartAtomId == current ? bond.EndAtomId : bond.StartAtomId;
                    if (parents.TryAdd(next, current)) queue.Enqueue(next);
                }
            if (!parents.ContainsKey(excluded.EndAtomId)) continue;
            var cycle = new List<Guid>(); var vertex = excluded.EndAtomId;
            while (vertex != Guid.Empty) { cycle.Add(vertex); vertex = parents[vertex]; }
            if (cycle.Count is < 3 or > 24 || !found.Add(string.Join("/", cycle.Order()))) continue;
            molecule.AddRing(new Ring(Guid.NewGuid(), RingTemplate.Polygon, cycle));
            if (found.Count >= 100) break;
        }
    }
}
