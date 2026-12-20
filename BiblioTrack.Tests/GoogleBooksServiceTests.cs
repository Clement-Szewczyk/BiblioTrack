using System.Net;
using System.Text;
using System.Collections.Concurrent;
using BiblioTrack.ApiService.Services;

namespace BiblioTrack.Tests;

public sealed class GoogleBooksServiceTests
{
    [Fact]
    public async Task SearchAsync_MapsGoogleBooksVolumeInfo()
    {
        const string responseJson = """
            {
              "items": [
                {
                  "id": "google-volume-id",
                  "volumeInfo": {
                    "title": "Le Petit Prince",
                    "authors": ["Antoine de Saint-Exupéry"],
                    "language": "fr",
                    "publisher": "Gallimard",
                    "publishedDate": "1943-04-06",
                    "industryIdentifiers": [
                      { "type": "ISBN_10", "identifier": "2070612759" },
                      { "type": "ISBN_13", "identifier": "9782070612759" }
                    ],
                    "pageCount": 96,
                    "imageLinks": { "thumbnail": "http://books.example/cover?zoom=5&edge=curl" }
                  }
                },
                { "id": "missing-title", "volumeInfo": {} }
              ]
            }
            """;

        using var client = CreateClient(_ => responseJson);
        var service = new GoogleBooksService(client);

        var result = Assert.Single(await service.SearchAsync("Le Petit Prince", CancellationToken.None));

        Assert.Equal("google-volume-id", result.GoogleBooksId);
        Assert.Equal("Le Petit Prince", result.Title);
        Assert.Equal("Antoine de Saint-Exupéry", result.Author);
        Assert.Equal("9782070612759", result.Isbn);
        Assert.Equal("Gallimard", result.Publisher);
        Assert.Equal(1943, result.PublicationYear);
        Assert.Equal("https://books.example/cover?zoom=1", result.CoverUrl);
        Assert.Equal(96, result.PageCount);
    }

    [Fact]
    public async Task GetByIdAsync_MapsPageCountFromGoogleBooks()
    {
        using var client = CreateClient(_ => """
            {
              "id": "google-volume-id",
              "volumeInfo": {
                "title": "Le Petit Prince",
                "authors": ["Antoine de Saint-Exupéry"],
                "pageCount": 96
              }
            }
            """);
        var service = new GoogleBooksService(client);

        var result = await service.GetByIdAsync("google-volume-id", CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("google-volume-id", result.GoogleBooksId);
        Assert.Equal(96, result.PageCount);
    }

    [Fact]
    public async Task GetByIsbnAsync_SearchesOnlyByIsbnAndRequiresAnExactIsbnMatch()
    {
        var requestUris = new ConcurrentBag<Uri>();
        using var client = CreateClient(request =>
        {
            requestUris.Add(request.RequestUri!);
            return """
                {
                  "items": [
                    {
                      "id": "different-isbn",
                      "volumeInfo": {
                        "title": "Another book",
                        "industryIdentifiers": [
                          { "type": "ISBN_13", "identifier": "9780000000000" }
                        ]
                      }
                    },
                    {
                      "id": "matching-isbn",
                      "volumeInfo": {
                        "title": "Le Petit Prince",
                        "industryIdentifiers": [
                          { "type": "ISBN_13", "identifier": "9782070612759" }
                        ]
                      }
                    }
                  ]
                }
                """;
        });
        var service = new GoogleBooksService(client);

        var result = await service.GetByIsbnAsync("978-2-07-061275-9", CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("matching-isbn", result.GoogleBooksId);
        var requestUri = Assert.Single(requestUris);
        Assert.Contains("q=isbn%3A9782070612759", requestUri.Query, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetByIsbnAsync_ReturnsNullWhenGoogleHasNoExactIsbnMatch()
    {
        using var client = CreateClient(_ => """
            {
              "items": [
                {
                  "id": "different-isbn",
                  "volumeInfo": {
                    "title": "Another book",
                    "industryIdentifiers": [
                      { "type": "ISBN_13", "identifier": "9780000000000" }
                    ]
                  }
                }
              ]
            }
            """);
        var service = new GoogleBooksService(client);

        var result = await service.GetByIsbnAsync("9782070612759", CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task SearchAsync_SearchesTitlesAndAuthorsInsteadOfIsbn()
    {
        var requestUris = new ConcurrentBag<Uri>();
        using var client = CreateClient(request =>
        {
            requestUris.Add(request.RequestUri!);
            return """{"items":[]}""";
        });
        var service = new GoogleBooksService(client);

        await service.SearchAsync("Le Petit Prince", CancellationToken.None);

        Assert.Equal(2, requestUris.Count);
        Assert.Contains(requestUris, uri =>
            uri.Query.Contains("q=intitle%3ALe%20Petit%20Prince", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(requestUris, uri =>
            uri.Query.Contains("q=inauthor%3ALe%20Petit%20Prince", StringComparison.OrdinalIgnoreCase));
        Assert.All(requestUris, uri =>
        {
            Assert.Contains("maxResults=10", uri.Query, StringComparison.Ordinal);
            Assert.Contains("country=FR", uri.Query, StringComparison.Ordinal);
            Assert.Contains("langRestrict=fr", uri.Query, StringComparison.Ordinal);
            Assert.DoesNotContain("isbn%3A", uri.Query, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public async Task SearchAsync_RestrictsResultsToSelectedLanguage()
    {
        var requestUris = new ConcurrentBag<Uri>();
        using var client = CreateClient(request =>
        {
            requestUris.Add(request.RequestUri!);
            return """
                {
                  "items": [
                    { "id": "french", "volumeInfo": { "title": "Le Hobbit", "language": "fr" } },
                    { "id": "german", "volumeInfo": { "title": "Der Hobbit", "language": "de" } }
                  ]
                }
                """;
        });
        var service = new GoogleBooksService(client);

        var results = await service.SearchAsync("The Hobbit", CancellationToken.None, "de");

        Assert.All(requestUris, uri =>
            Assert.Contains("langRestrict=de", uri.Query, StringComparison.Ordinal));
        Assert.All(results, result => Assert.Equal("Der Hobbit", result.Title));
        Assert.Single(results);
    }

    [Fact]
    public async Task SearchAsync_DoesNotRestrictResultsWhenAllLanguagesAreSelected()
    {
        var requestUris = new ConcurrentBag<Uri>();
        using var client = CreateClient(request =>
        {
            requestUris.Add(request.RequestUri!);
            return """{"items":[]}""";
        });
        var service = new GoogleBooksService(client);

        await service.SearchAsync("The Hobbit", CancellationToken.None, "all");

        Assert.All(requestUris, uri =>
            Assert.DoesNotContain("langRestrict=", uri.Query, StringComparison.Ordinal));
    }

    [Fact]
    public async Task SearchAsync_RequestsTheSelectedStartIndex()
    {
        var requestUris = new ConcurrentBag<Uri>();
        using var client = CreateClient(request =>
        {
            requestUris.Add(request.RequestUri!);
            return """{"items":[]}""";
        });
        var service = new GoogleBooksService(client);

        await service.SearchAsync("The Hobbit", CancellationToken.None, "en", 20);

        Assert.All(requestUris, uri =>
            Assert.Contains("startIndex=20", uri.Query, StringComparison.Ordinal));
    }

    private static HttpClient CreateClient(Func<HttpRequestMessage, string> responseFactory) =>
        new(new StubHttpMessageHandler(request =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseFactory(request), Encoding.UTF8, "application/json")
            }));

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(responseFactory(request));
    }
}
