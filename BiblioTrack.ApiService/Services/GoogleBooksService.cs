using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Net;
using BiblioTrack.Contracts;

namespace BiblioTrack.ApiService.Services;

public sealed partial class GoogleBooksService(HttpClient httpClient) : IGoogleBooksService
{
    private const string ApiEndpoint = "https://www.googleapis.com/books/v1/volumes";

    public async Task<IReadOnlyList<BookSearchResult>> SearchAsync(
        string query,
        CancellationToken cancellationToken,
        string? language = "fr",
        int startIndex = 0)
    {
        var titleResults = SearchFilteredAsync($"intitle:{query}", language, startIndex, cancellationToken);
        var authorResults = SearchFilteredAsync($"inauthor:{query}", language, startIndex, cancellationToken);
        var results = await Task.WhenAll(titleResults, authorResults);

        return results
            .SelectMany(result => result)
            .DistinctBy(book => book.GoogleBooksId)
            .ToArray();
    }

    public async Task<BookSearchResult?> GetByIdAsync(
        string googleBooksId,
        CancellationToken cancellationToken)
    {
        var apiKey = Environment.GetEnvironmentVariable("GOOGLE_BOOKS_API_KEY")?.Trim();
        var requestUri = $"{ApiEndpoint}/{Uri.EscapeDataString(googleBooksId)}";
        var parameters = new Dictionary<string, string>
        {
            ["hl"] = "fr",
        };
        if (!string.IsNullOrEmpty(apiKey))
        {
            parameters["key"] = apiKey;
        }
        requestUri += $"?{string.Join("&", parameters.Select(parameter =>
            $"{Uri.EscapeDataString(parameter.Key)}={Uri.EscapeDataString(parameter.Value)}"))}";

        using var response = await httpClient.GetAsync(requestUri, cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        var item = await response.Content.ReadFromJsonAsync<GoogleBookItem>(
            cancellationToken: cancellationToken)
            ?? throw new JsonException("Google Books returned an empty response.");

        return MapBook(item);
    }

    public async Task<BookSearchResult?> GetByIsbnAsync(
        string isbn,
        CancellationToken cancellationToken)
    {
        var parameters = new Dictionary<string, string>
        {
            ["q"] = $"isbn:{IsbnNormalizer.Normalize(isbn)}",
            ["maxResults"] = "10",
            ["country"] = "FR",
            ["hl"] = "fr"
        };
        var apiKey = Environment.GetEnvironmentVariable("GOOGLE_BOOKS_API_KEY")?.Trim();
        if (!string.IsNullOrEmpty(apiKey))
        {
            parameters["key"] = apiKey;
        }

        var requestUri = $"{ApiEndpoint}?{string.Join("&", parameters.Select(parameter =>
            $"{Uri.EscapeDataString(parameter.Key)}={Uri.EscapeDataString(parameter.Value)}"))}";
        using var response = await httpClient.GetAsync(requestUri, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<GoogleBooksResponse>(
            cancellationToken: cancellationToken)
            ?? throw new JsonException("Google Books returned an empty response.");

        return result.Items?
            .Where(item => item.VolumeInfo?.IndustryIdentifiers?.Any(identifier =>
                IsbnNormalizer.Normalize(identifier.Identifier)
                    == IsbnNormalizer.Normalize(isbn)) == true)
            .Select(MapBook)
            .FirstOrDefault(book => book is not null);
    }

    private async Task<IReadOnlyList<BookSearchResult>> SearchFilteredAsync(
        string filteredQuery,
        string? language,
        int startIndex,
        CancellationToken cancellationToken)
    {
        var parameters = new Dictionary<string, string>
        {
            ["q"] = filteredQuery,
            ["maxResults"] = "10",
            ["startIndex"] = Math.Max(0, startIndex).ToString(CultureInfo.InvariantCulture),
            ["country"] = "FR",
            ["hl"] = "fr"
        };
        if (!string.IsNullOrWhiteSpace(language)
            && !string.Equals(language, "all", StringComparison.OrdinalIgnoreCase))
        {
            parameters["langRestrict"] = language;
        }

        var apiKey = Environment.GetEnvironmentVariable("GOOGLE_BOOKS_API_KEY")?.Trim();
        if (!string.IsNullOrEmpty(apiKey))
        {
            parameters["key"] = apiKey;
        }

        var requestUri = $"{ApiEndpoint}?{string.Join("&", parameters.Select(parameter =>
            $"{Uri.EscapeDataString(parameter.Key)}={Uri.EscapeDataString(parameter.Value)}"))}";
        using var response = await httpClient.GetAsync(requestUri, cancellationToken);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<GoogleBooksResponse>(
            cancellationToken: cancellationToken)
            ?? throw new JsonException("Google Books returned an empty response.");

        return result.Items?
            .Where(item => MatchesLanguage(item.VolumeInfo?.Language, language))
            .Select(MapBook)
            .Where(book => book is not null)
            .Select(book => book!)
            .ToArray() ?? [];
    }

    private static bool MatchesLanguage(string? volumeLanguage, string? selectedLanguage)
    {
        if (string.IsNullOrWhiteSpace(selectedLanguage)
            || string.Equals(selectedLanguage, "all", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return !string.IsNullOrWhiteSpace(volumeLanguage)
            && volumeLanguage.StartsWith(
                selectedLanguage,
                StringComparison.OrdinalIgnoreCase);
    }

    private static BookSearchResult? MapBook(GoogleBookItem item)
    {
        var volume = item.VolumeInfo;
        if (string.IsNullOrWhiteSpace(item.Id) || string.IsNullOrWhiteSpace(volume?.Title))
        {
            return null;
        }

        var isbn = volume.IndustryIdentifiers?
            .FirstOrDefault(identifier => identifier.Type == "ISBN_13")?.Identifier
            ?? volume.IndustryIdentifiers?
                .FirstOrDefault(identifier => identifier.Type == "ISBN_10")?.Identifier;
        var publishedDate = volume.PublishedDate;
        int? publicationYear = publishedDate is { Length: >= 4 }
            && int.TryParse(publishedDate.AsSpan(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out var year)
            ? year
            : null;

        return new BookSearchResult(
            item.Id,
            volume.Title.Trim(),
            volume.Authors is { Length: > 0 } ? string.Join(", ", volume.Authors) : "Auteur inconnu",
            isbn,
            volume.Publisher,
            publicationYear,
            GetCoverUrl(volume.ImageLinks),
            volume.PageCount is > 0 ? volume.PageCount : null,
            IsFrench(volume.Language) ? GetDescription(volume.Description) : null);
    }

    private static string? GetCoverUrl(GoogleBookImageLinks? imageLinks)
    {
        if (imageLinks is null)
        {
            return null;
        }

        var url = imageLinks.ExtraLarge
            ?? imageLinks.Large
            ?? imageLinks.Medium
            ?? imageLinks.Thumbnail
            ?? imageLinks.Small
            ?? imageLinks.SmallThumbnail;

        if (url is null)
        {
            return null;
        }

        url = url
            .Replace("http://", "https://", StringComparison.OrdinalIgnoreCase)
            .Replace("&edge=curl", "", StringComparison.Ordinal);
        return ZoomPattern().Replace(url, "$1zoom=1");
    }

    private static string? GetDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var text = Regex.Replace(description, "<[^>]+>", " ");
        text = WebUtility.HtmlDecode(text);
        text = Regex.Replace(text, @"\s+", " ").Trim();
        return text.Length == 0 ? null : text;
    }

    private static bool IsFrench(string? language)
        => language?.StartsWith("fr", StringComparison.OrdinalIgnoreCase) == true;

    private sealed record GoogleBooksResponse(
        [property: JsonPropertyName("items")] GoogleBookItem[]? Items);

    private sealed record GoogleBookItem(
        [property: JsonPropertyName("id")] string? Id,
        [property: JsonPropertyName("volumeInfo")] GoogleBookVolumeInfo? VolumeInfo);

    private sealed record GoogleBookVolumeInfo(
        [property: JsonPropertyName("title")] string? Title,
        [property: JsonPropertyName("authors")] string[]? Authors,
        [property: JsonPropertyName("publisher")] string? Publisher,
        [property: JsonPropertyName("publishedDate")] string? PublishedDate,
        [property: JsonPropertyName("industryIdentifiers")] GoogleBookIdentifier[]? IndustryIdentifiers,
        [property: JsonPropertyName("imageLinks")] GoogleBookImageLinks? ImageLinks,
        [property: JsonPropertyName("pageCount")] int? PageCount,
        [property: JsonPropertyName("description")] string? Description,
        [property: JsonPropertyName("language")] string? Language);

    private sealed record GoogleBookIdentifier(
        [property: JsonPropertyName("type")] string Type,
        [property: JsonPropertyName("identifier")] string Identifier);

    private sealed record GoogleBookImageLinks(
        [property: JsonPropertyName("extraLarge")] string? ExtraLarge,
        [property: JsonPropertyName("large")] string? Large,
        [property: JsonPropertyName("medium")] string? Medium,
        [property: JsonPropertyName("thumbnail")] string? Thumbnail,
        [property: JsonPropertyName("small")] string? Small,
        [property: JsonPropertyName("smallThumbnail")] string? SmallThumbnail);

    [GeneratedRegex("([?&])zoom=\\d+", RegexOptions.IgnoreCase)]
    private static partial Regex ZoomPattern();
}
