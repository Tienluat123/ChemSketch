using System.Globalization;
using System.Text;
using ChemSketch.Application.Documents;

namespace ChemSketch.Infrastructure.Lookup;

/// <summary>A small, explicit vocabulary; ambiguous descriptions are never guessed.</summary>
public static class CompoundNameAliases
{
    private static readonly (string Vietnamese, string English)[] names =
    [
        ("axit axetic", "acetic acid"), ("axit fomic", "formic acid"),
        ("axit salicylic", "salicylic acid"), ("axit benzoic", "benzoic acid"),
        ("etanol", "ethanol"), ("metanol", "methanol"), ("benzen", "benzene"),
        ("toluen", "toluene"), ("axeton", "acetone"), ("phenol", "phenol"),
        ("cafein", "caffeine"), ("aspirin", "aspirin"), ("paraxetamol", "paracetamol"),
        ("paracetamol", "paracetamol"), ("nicotin", "nicotine"), ("glixerol", "glycerol"),
        ("glyxin", "glycine"), ("stiren", "styrene"), ("quinidin", "quinidine"),
        ("quinin", "quinine")
    ];

    public static string Resolve(string query)
    {
        var normalized = Normalize(query);
        foreach (var (vietnamese, english) in names)
        {
            if (Normalize(vietnamese) == normalized)
                return english;
        }
        return query.Trim();
    }

    public static IReadOnlyList<StructureSuggestion> Suggest(string query)
    {
        var normalized = Normalize(query);
        if (normalized.Length < 2)
            return Array.Empty<StructureSuggestion>();
        return names.Where(name => Normalize(name.Vietnamese).Contains(normalized, StringComparison.Ordinal)
                || name.English.Contains(normalized, StringComparison.OrdinalIgnoreCase))
            .DistinctBy(name => name.English)
            .Take(6)
            .Select(name => new StructureSuggestion(name.English, name.English, "Tên thường dùng: " + name.Vietnamese))
            .ToArray();
    }

    private static string Normalize(string text)
    {
        var letters = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD)
            .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            .Select(character => character == 'đ' ? 'd' : character);
        return string.Join(' ', new string(letters.ToArray()).Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
