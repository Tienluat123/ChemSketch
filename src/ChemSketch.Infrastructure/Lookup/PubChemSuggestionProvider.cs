using System.Net;
using System.Text.Json;
using ChemSketch.Application.Documents;

namespace ChemSketch.Infrastructure.Lookup;

public sealed class PubChemSuggestionProvider : IStructureSuggestionProvider
{
    private static readonly HttpClient sharedClient = new() { Timeout = TimeSpan.FromSeconds(8), MaxResponseContentBufferSize = 512_000 };
    private readonly HttpClient client;
    private readonly Dictionary<string, (DateTimeOffset Time, IReadOnlyList<StructureSuggestion> Items)> cache = new(StringComparer.OrdinalIgnoreCase);

    public PubChemSuggestionProvider(HttpClient? client = null) => this.client = client ?? sharedClient;

    public async Task<IReadOnlyList<StructureSuggestion>> SuggestAsync(string query, CancellationToken cancellationToken = default)
    {
        query = query.Trim();
        if (query.Length is < 2 or > 200 || long.TryParse(query, out _))
            return Array.Empty<StructureSuggestion>();
        lock (cache)
        {
            if (cache.TryGetValue(query, out var saved) && DateTimeOffset.UtcNow - saved.Time < TimeSpan.FromMinutes(5))
                return saved.Items;
        }

        var term = CompoundNameAliases.Resolve(query);
        using var request = new HttpRequestMessage(HttpMethod.Get,
            "https://pubchem.ncbi.nlm.nih.gov/rest/autocomplete/compound/" + Uri.EscapeDataString(term) + "/json?limit=6");
        request.Headers.UserAgent.ParseAdd("ChemSketch/1.0");
        using var response = await client.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return Array.Empty<StructureSuggestion>();
        if ((int)response.StatusCode is 429 or 503)
            throw new InvalidOperationException("PubChem đang bận; bạn vẫn có thể tra trực tiếp tên hoặc CID.");
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        var suggestions = new List<StructureSuggestion>();
        if (json.RootElement.TryGetProperty("dictionary_terms", out var terms)
            && terms.TryGetProperty("compound", out var compounds) && compounds.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in compounds.EnumerateArray().Take(6))
            {
                if (item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 and <= 200 } name)
                    suggestions.Add(new(name, name, "Tên gợi ý từ PubChem"));
            }
        }
        cancellationToken.ThrowIfCancellationRequested();
        var result = suggestions.DistinctBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        lock (cache)
        {
            if (cache.Count >= 32)
                cache.Remove(cache.MinBy(item => item.Value.Time).Key);
            cache[query] = (DateTimeOffset.UtcNow, result);
        }
        return result;
    }
}
