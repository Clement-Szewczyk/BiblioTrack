using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BiblioTrack.Contracts;

namespace BiblioTrack.Web.Services;

public sealed class BooksApiClient(HttpClient httpClient)
{
    public async Task<IReadOnlyList<LibraryBookResponse>> GetLibraryAsync(
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, "/api/library/books");
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await httpClient.SendAsync(message, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<LibraryBookResponse>>(cancellationToken)
            ?? throw new JsonException("The API returned an empty library response.");
    }

    public async Task<IReadOnlyList<RecentBookResponse>> GetRecentAsync(CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync("/api/books/recent", cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<RecentBookResponse>>(cancellationToken)
            ?? [];
    }

    public async Task<IReadOnlyList<BookSearchResult>> SearchAsync(
        string query,
        CancellationToken cancellationToken = default,
        string? language = "fr",
        int startIndex = 0)
    {
        var languageParameter = string.IsNullOrWhiteSpace(language)
            ? ""
            : $"&language={Uri.EscapeDataString(language)}";
        using var response = await httpClient.GetAsync(
            $"/api/books/search?query={Uri.EscapeDataString(query)}{languageParameter}&startIndex={startIndex}",
            cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<BookSearchResult>>(cancellationToken)
            ?? [];
    }

    public async Task<BookSearchResult> GetGoogleBookDetailsAsync(
        string googleBooksId,
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync(
            $"/api/books/{Uri.EscapeDataString(googleBooksId)}",
            cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<BookSearchResult>(cancellationToken)
            ?? throw new JsonException("The API returned an empty Google Books response.");
    }

    public async Task<AddBookToLibraryResponse> AddToLibraryAsync(
        AddBookToLibraryRequest request,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "/api/library/books")
        {
            Content = JsonContent.Create(request)
        };
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await httpClient.SendAsync(message, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<AddBookToLibraryResponse>(cancellationToken)
            ?? throw new JsonException("The API returned an empty library response.");
    }

    public async Task<LibraryBookResponse> UpdateLibraryBookAsync(
        int userBookId,
        UpdateLibraryBookRequest request,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        using var message = new HttpRequestMessage(HttpMethod.Put, $"/api/library/books/{userBookId}")
        {
            Content = JsonContent.Create(request)
        };
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await httpClient.SendAsync(message, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<LibraryBookResponse>(cancellationToken)
            ?? throw new JsonException("The API returned an empty library book response.");
    }
}
