using System.Net;
using System.Text;
using BiblioTrack.Web.Services;

namespace BiblioTrack.Tests;

public sealed class BooksApiClientTests
{
    [Fact]
    public async Task ImportLibraryCsvAsync_ThrowsTheApiProblemDetailForBadRequest()
    {
        using var httpClient = new HttpClient(new StubHttpMessageHandler(
            new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent(
                    """{"title":"Fichier CSV invalide","detail":"Le CSV doit contenir les colonnes « code ISBN » et « titre »."}""",
                    Encoding.UTF8,
                    "application/problem+json")
            }))
        {
            BaseAddress = new Uri("https://bibliotrack.test")
        };
        var client = new BooksApiClient(httpClient);
        await using var csv = new MemoryStream(Encoding.UTF8.GetBytes("invalid,csv"));

        var exception = await Assert.ThrowsAsync<HttpRequestException>(() =>
            client.ImportLibraryCsvAsync(csv, "books.csv", "access-token"));

        Assert.Equal(HttpStatusCode.BadRequest, exception.StatusCode);
        Assert.Equal("Le CSV doit contenir les colonnes « code ISBN » et « titre ».", exception.Message);
    }

    private sealed class StubHttpMessageHandler(HttpResponseMessage response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(response);
    }
}
