using System.Text.Json;
using System.Text.Json.Serialization;
using ChemSketch.Application.Persistence;
using ChemSketch.Domain.Chemistry;
using ChemSketch.Domain.Documents;
using ChemSketch.Domain.Geometry;

namespace ChemSketch.Infrastructure.Persistence;

public sealed class JsonDocumentSerializer : IDocumentSerializer
{
    private static readonly JsonSerializerOptions options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter<BondOrder>(), new JsonStringEnumConverter<BondStyle>(),
            new JsonStringEnumConverter<RingTemplate>(), new JsonStringEnumConverter<DiagramItemKind>(), new JsonStringEnumConverter<AtomLabelKind>(),
            new JsonStringEnumConverter<PartialCharge>(), new JsonStringEnumConverter<BondKind>(), new JsonStringEnumConverter<BracketKind>(),
            new JsonStringEnumConverter<ProjectionKind>(), new JsonStringEnumConverter<RingFace>(), new JsonStringEnumConverter<DiagramAnchorKind>() }
    };

    public string Serialize(ChemicalDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var file = new
        {
            FormatVersion = 4,
            Document = document
        };
        return JsonSerializer.Serialize(file, options) + Environment.NewLine;
    }

    public ChemicalDocument Deserialize(string contents)
    {
        if (string.IsNullOrWhiteSpace(contents))
        {
            throw new InvalidDataException("The document file is empty.");
        }

        try
        {
            using var file = JsonDocument.Parse(contents);
            var root = file.RootElement;
            var version = root.GetProperty("formatVersion").GetInt32();
            if (version is not (1 or 2 or 3 or 4))
            {
                throw new InvalidDataException($"Unsupported document format version: {version}.");
            }

            var data = root.GetProperty("document");
            var title = data.GetProperty("title").GetString()
                ?? throw new InvalidDataException("The document title is missing.");
            var document = new ChemicalDocument(ReadId(data, "id"), title);
            var atomIds = new HashSet<Guid>();
            var bondIds = new HashSet<Guid>();

            foreach (var moleculeData in data.GetProperty("molecules").EnumerateArray())
            {
                var molecule = new Molecule();
                foreach (var atomData in moleculeData.GetProperty("atoms").EnumerateArray())
                {
                    var atom = ReadAtom(atomData);
                    if (!atomIds.Add(atom.Id))
                    {
                        throw new InvalidDataException("The document contains duplicate atom IDs.");
                    }

                    molecule.AddAtom(atom);
                }

                foreach (var bondData in moleculeData.GetProperty("bonds").EnumerateArray())
                {
                    var bond = ReadBond(bondData);
                    if (!bondIds.Add(bond.Id))
                    {
                        throw new InvalidDataException("The document contains duplicate bond IDs.");
                    }

                    molecule.AddBond(bond);
                }

                if (moleculeData.TryGetProperty("origins", out var origins))
                {
                    foreach (var origin in origins.EnumerateArray())
                        molecule.AddOrigin(origin.Deserialize<StructureOrigin>(options)
                            ?? throw new InvalidDataException("Invalid structure origin."));
                }

                if (moleculeData.TryGetProperty("rings", out var rings))
                {
                    foreach (var ringData in rings.EnumerateArray())
                    {
                        var template = ringData.GetProperty("template").Deserialize<RingTemplate>(options);
                        var ids = ringData.GetProperty("atomIds").EnumerateArray().Select(value => value.GetGuid());
                        molecule.AddRing(new Ring(ReadId(ringData, "id"), template, ids));
                    }
                }

                if (moleculeData.TryGetProperty("groups", out var groups))
                    foreach (var group in groups.EnumerateArray())
                        molecule.SetGroup(group.Deserialize<ChemicalGroup>(options) ?? throw new InvalidDataException("Invalid group."));
                if (moleculeData.TryGetProperty("brackets", out var brackets))
                    foreach (var bracket in brackets.EnumerateArray())
                        molecule.SetBracket(bracket.Deserialize<ChemicalBracket>(options) ?? throw new InvalidDataException("Invalid bracket."));
                if (moleculeData.TryGetProperty("projections", out var projections))
                    foreach (var projection in projections.EnumerateArray())
                        molecule.AddProjection(projection.Deserialize<DrawingProjection>(options) ?? throw new InvalidDataException("Invalid projection."));
                if (moleculeData.TryGetProperty("substituents", out var substituents))
                    foreach (var item in substituents.EnumerateArray())
                        molecule.SetSubstituent(item.Deserialize<RingSubstituent>(options) ?? throw new InvalidDataException("Invalid substituent."));
                document.AddMolecule(molecule);
            }

            if (data.TryGetProperty("diagramItems", out var items))
            {
                foreach (var item in items.EnumerateArray())
                    document.AddDiagramItem(new DiagramItem(ReadId(item, "id"),
                        item.GetProperty("kind").Deserialize<DiagramItemKind>(options),
                        ReadPoint(item.GetProperty("start")), ReadPoint(item.GetProperty("end")),
                        item.GetProperty("text").GetString()!, item.GetProperty("aboveText").GetString()!,
                        item.GetProperty("belowText").GetString()!)
                    {
                        Bend = item.TryGetProperty("bend", out var bend) ? bend.GetDouble() : 0,
                        StartAnchor = item.TryGetProperty("startAnchor", out var startAnchor) ? startAnchor.Deserialize<DiagramAnchor>(options) : null,
                        EndAnchor = item.TryGetProperty("endAnchor", out var endAnchor) ? endAnchor.Deserialize<DiagramAnchor>(options) : null
                    });
            }

            document.SynchronizeMechanisms();
            return document;
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException
            or InvalidOperationException or FormatException or ArgumentException or OverflowException)
        {
            throw new InvalidDataException("The file is not a valid ChemSketch JSON document.", exception);
        }
    }

    private static Atom ReadAtom(JsonElement data)
    {
        var elementData = data.GetProperty("element");
        var symbol = elementData.GetProperty("symbol").GetString();
        var atomicNumber = elementData.GetProperty("atomicNumber").GetInt32();
        if (string.IsNullOrWhiteSpace(symbol) || atomicNumber <= 0)
        {
            throw new InvalidDataException("An atom has an invalid element.");
        }

        var positionData = data.GetProperty("position");
        var position = new Point2D(positionData.GetProperty("x").GetDouble(), positionData.GetProperty("y").GetDouble());
        if (!double.IsFinite(position.X) || !double.IsFinite(position.Y))
        {
            throw new InvalidDataException("An atom has invalid coordinates.");
        }

        var showCarbonLabel = data.TryGetProperty("showCarbonLabel", out var labelData) && labelData.GetBoolean();
        var element = new Element(symbol, atomicNumber);
        var notation = data.TryGetProperty("notation", out var notationData)
            ? notationData.Deserialize<AtomNotation>(options) ?? throw new InvalidDataException("Missing atom notation.")
            : new AtomNotation();
        notation.Validate(element);
        return new Atom(ReadId(data, "id"), element, position,
            data.GetProperty("charge").GetInt32(), showCarbonLabel, notation);
    }

    private static Bond ReadBond(JsonElement data)
    {
        var order = data.GetProperty("order").Deserialize<BondOrder>(options);
        if (!Enum.IsDefined(order))
        {
            throw new InvalidDataException("A bond has an unsupported order.");
        }

        var style = data.TryGetProperty("style", out var styleData)
            ? styleData.Deserialize<BondStyle>(options) : BondStyle.Plain;
        if (!Enum.IsDefined(style) || style != BondStyle.Plain && order != BondOrder.Single)
            throw new InvalidDataException("A bond has an invalid stereochemical style.");
        var reversed = data.TryGetProperty("stereoReversed", out var reverseData) && reverseData.GetBoolean();
        var kind = data.TryGetProperty("kind", out var kindData) ? kindData.Deserialize<BondKind>(options) : BondKind.Covalent;
        var direction = data.TryGetProperty("directionReversed", out var directionData) && directionData.GetBoolean();
        var stereo = data.TryGetProperty("stereoLabel", out var stereoData) ? stereoData.GetString()! : "";
        if (!Enum.IsDefined(kind) || stereo is not ("" or "E" or "Z" or "cis" or "trans"))
            throw new InvalidDataException("Invalid bond kind or stereo label.");
        return new Bond(ReadId(data, "id"), ReadId(data, "startAtomId"), ReadId(data, "endAtomId"), order, style, reversed, kind, direction, stereo);
    }

    private static Point2D ReadPoint(JsonElement data) => new(data.GetProperty("x").GetDouble(), data.GetProperty("y").GetDouble());

    private static Guid ReadId(JsonElement data, string propertyName)
    {
        var id = data.GetProperty(propertyName).GetGuid();
        if (id == Guid.Empty)
        {
            throw new InvalidDataException("The document contains an empty ID.");
        }

        return id;
    }
}
