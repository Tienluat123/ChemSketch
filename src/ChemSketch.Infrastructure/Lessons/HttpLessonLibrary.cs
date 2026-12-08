using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ChemSketch.Application.Lessons;

namespace ChemSketch.Infrastructure.Lessons;

public sealed class HttpLessonLibrary : ILessonLibrary
{
    private readonly HttpClient client;
    public HttpLessonLibrary(HttpClient client) => this.client = client;

    public async Task<LessonPage> SearchAsync(string query, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        using var response = await client.GetAsync($"api/lessons/?query={Uri.EscapeDataString(query)}&page={page}&pageSize={pageSize}", cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<LessonPage>(cancellationToken)
            ?? throw new InvalidDataException("Thư viện trả về danh sách không hợp lệ.");
    }

    public async Task<LessonContent?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await client.GetAsync($"api/lessons/{id}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadContentAsync(response, cancellationToken);
    }

    public async Task<LessonContent> CreateAsync(LessonDraft draft, CancellationToken cancellationToken = default)
    {
        using var response = await client.PostAsJsonAsync("api/lessons/", draft, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadContentAsync(response, cancellationToken);
    }

    public async Task<LessonContent?> UpdateAsync(Guid id, LessonDraft draft, CancellationToken cancellationToken = default)
    {
        using var response = await client.PutAsJsonAsync($"api/lessons/{id}", draft, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        await EnsureSuccessAsync(response, cancellationToken);
        return await ReadContentAsync(response, cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid id, long expectedVersion, CancellationToken cancellationToken = default)
    {
        using var response = await client.DeleteAsync($"api/lessons/{id}?expectedVersion={expectedVersion}", cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound) return false;
        await EnsureSuccessAsync(response, cancellationToken);
        return true;
    }

    private static async Task<LessonContent> ReadContentAsync(HttpResponseMessage response, CancellationToken token)
        => await response.Content.ReadFromJsonAsync<LessonContent>(token)
            ?? throw new InvalidDataException("Thư viện trả về bài giảng không hợp lệ.");

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken token)
    {
        if (response.IsSuccessStatusCode) return;
        if (response.StatusCode == HttpStatusCode.Conflict) throw new LessonConflictException();
        var message = response.StatusCode == HttpStatusCode.RequestEntityTooLarge
            ? "Bản vẽ quá lớn để lưu vào thư viện." : "Thư viện chưa thực hiện được yêu cầu. Hãy thử lại.";
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>(token);
            if (problem.TryGetProperty("detail", out var detail) && detail.GetString() is { Length: > 0 } text)
                message = text;
        }
        catch (JsonException) { }
        throw new InvalidOperationException(message);
    }
}
