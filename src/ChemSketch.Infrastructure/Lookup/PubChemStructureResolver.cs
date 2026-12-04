using System.Net;
using ChemSketch.Application.Documents;

namespace ChemSketch.Infrastructure.Lookup;

public sealed class PubChemStructureResolver : IStructureResolver
{
    private static readonly HttpClient client = new() { Timeout = TimeSpan.FromSeconds(25), MaxResponseContentBufferSize = 5_000_000 };
    public async Task<ResolvedStructure> ResolveAsync(string nameOrCid, CancellationToken cancellationToken = default)
    {
        var query = CompoundNameAliases.Resolve(nameOrCid);
        if (query.Length is 0 or > 200) throw new ArgumentException("Nhập tên chất hoặc CID hợp lệ.");
        var identifier = int.TryParse(query, out var cid) && cid > 0 ? "cid/" + cid : "name/" + Uri.EscapeDataString(query);
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://pubchem.ncbi.nlm.nih.gov/rest/pug/compound/" + identifier + "/record/JSON?record_type=2d");
        request.Headers.UserAgent.ParseAdd("ChemSketch/1.0");
        using var response = await client.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) throw new InvalidOperationException("Không tìm thấy chất. Thử tên English hoặc CID từ PubChem.");
        if ((int)response.StatusCode is 429 or 503) throw new InvalidOperationException("PubChem đang bận. Hãy thử lại sau một lát.");
        response.EnsureSuccessStatusCode();
        return PubChemStructureParser.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
    }
}
