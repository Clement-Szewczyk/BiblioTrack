using System.Net.Http.Json;
using BiblioTrack.Contracts;

namespace BiblioTrack.Web.Services;

public sealed class BooksApiClient(HttpClient httpClient)
{
    public async Task<IReadOnlyList<RecentBookResponse>> GetRecentAsync(CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync("/api/books/recent", cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<RecentBookResponse>>(cancellationToken)
            ?? [];
    }

    public async Task<IReadOnlyList<BookSearchResult>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync(
            $"/api/books/search?query={Uri.EscapeDataString(query)}",
            cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<BookSearchResult>>(cancellationToken)
            ?? [];
    }
}
