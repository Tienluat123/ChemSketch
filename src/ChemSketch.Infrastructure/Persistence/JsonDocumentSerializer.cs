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
        Converters = { new JsonStringEnumConverter<BondOrder>() }
    };

    public string Serialize(ChemicalDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var file = new { FormatVersion = 1, Document = document };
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
            if (version != 1)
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

                document.AddMolecule(molecule);
            }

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

        return new Atom(ReadId(data, "id"), new Element(symbol, atomicNumber), position, data.GetProperty("charge").GetInt32());
    }

    private static Bond ReadBond(JsonElement data)
    {
        var order = data.GetProperty("order").Deserialize<BondOrder>(options);
        if (!Enum.IsDefined(order))
        {
            throw new InvalidDataException("A bond has an unsupported order.");
        }

        return new Bond(ReadId(data, "id"), ReadId(data, "startAtomId"), ReadId(data, "endAtomId"), order);
    }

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
