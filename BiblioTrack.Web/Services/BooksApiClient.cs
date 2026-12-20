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

    public async Task<ImportLibraryCsvResponse> ImportLibraryCsvAsync(
        Stream csvStream,
        string fileName,
        string accessToken,
        CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent();
        var fileContent = new StreamContent(csvStream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        content.Add(fileContent, "file", fileName);

        using var message = new HttpRequestMessage(HttpMethod.Post, "/api/library/books/import")
        {
            Content = content
        };
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await httpClient.SendAsync(message, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var detail = await ReadBadRequestDetailAsync(response, cancellationToken);
            throw new HttpRequestException(
                detail ?? "L’API a renvoyé une erreur pendant l’import.",
                null,
                response.StatusCode);
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ImportLibraryCsvResponse>(cancellationToken)
            ?? throw new JsonException("The API returned an empty CSV import response.");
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

    public async Task<IReadOnlyList<CollectionResponse>> GetCollectionsAsync(
        string accessToken,
        CancellationToken cancellationToken = default) =>
        await SendAsync<List<CollectionResponse>>(
            HttpMethod.Get, "/api/collections", accessToken, null, cancellationToken);

    public async Task<CollectionResponse> CreateCollectionAsync(
        CreateCollectionRequest request,
        string accessToken,
        CancellationToken cancellationToken = default) =>
        await SendAsync<CollectionResponse>(
            HttpMethod.Post, "/api/collections", accessToken, request, cancellationToken);

    public async Task DeleteCollectionAsync(
        int collectionId,
        string accessToken,
        CancellationToken cancellationToken = default) =>
        await SendAsync(
            HttpMethod.Delete, $"/api/collections/{collectionId}", accessToken, null, cancellationToken);

    public async Task AddBookToCollectionAsync(
        int collectionId,
        int userBookId,
        string accessToken,
        CancellationToken cancellationToken = default) =>
        await SendAsync(
            HttpMethod.Post,
            $"/api/collections/{collectionId}/books",
            accessToken,
            new AddBookToCollectionRequest { UserBookId = userBookId },
            cancellationToken);

    public async Task RemoveBookFromCollectionAsync(
        int collectionId,
        int userBookId,
        string accessToken,
        CancellationToken cancellationToken = default) =>
        await SendAsync(
            HttpMethod.Delete,
            $"/api/collections/{collectionId}/books/{userBookId}",
            accessToken,
            null,
            cancellationToken);

    public async Task<IReadOnlyList<AdminUserResponse>> GetAdminUsersAsync(
        string accessToken,
        CancellationToken cancellationToken = default) =>
        await SendAsync<List<AdminUserResponse>>(
            HttpMethod.Get, "/api/admin/users", accessToken, null, cancellationToken);

    public async Task<AdminUserResponse> SetUserActiveAsync(
        Guid userId,
        bool isActive,
        string accessToken,
        CancellationToken cancellationToken = default) =>
        await SendAsync<AdminUserResponse>(
            HttpMethod.Put,
            $"/api/admin/users/{userId}/active",
            accessToken,
            new SetUserActiveRequest { IsActive = isActive },
            cancellationToken);

    private async Task<T> SendAsync<T>(
        HttpMethod method,
        string uri,
        string accessToken,
        object? body,
        CancellationToken cancellationToken)
    {
        using var response = await SendCoreAsync(method, uri, accessToken, body, cancellationToken);
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
            ?? throw new JsonException($"The API returned an empty response for {uri}.");
    }

    private async Task SendAsync(
        HttpMethod method,
        string uri,
        string accessToken,
        object? body,
        CancellationToken cancellationToken)
    {
        using var response = await SendCoreAsync(method, uri, accessToken, body, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendCoreAsync(
        HttpMethod method,
        string uri,
        string accessToken,
        object? body,
        CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(method, uri);
        if (body is not null)
        {
            message.Content = JsonContent.Create(body);
        }

        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await httpClient.SendAsync(message, cancellationToken);
        try
        {
            response.EnsureSuccessStatusCode();
            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    private static async Task<string?> ReadBadRequestDetailAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.StatusCode != System.Net.HttpStatusCode.BadRequest)
        {
            return null;
        }

        try
        {
            using var document = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken);
            if (!document.RootElement.TryGetProperty("detail", out var detail)
                || detail.ValueKind != JsonValueKind.String)
            {
                return null;
            }

            var message = detail.GetString();
            return string.IsNullOrWhiteSpace(message) ? null : message;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
