using System.Text;
using BiblioTrack.ApiService.Services;
using BiblioTrack.Contracts;
using Microsoft.Extensions.Logging.Abstractions;

namespace BiblioTrack.Tests;

public sealed class BookImportServiceTests
{
    [Fact]
    public async Task ImportCsvAsync_UsesIsbnOnlyAndReturnsBooksNotFoundByGoogle()
    {
        var catalog = new StubGoogleBooksService();
        var library = new StubBookService();
        var service = new BookImportService(catalog, library, NullLogger<BookImportService>.Instance);
        await using var csv = new MemoryStream(Encoding.UTF8.GetBytes(
            "code ISBN,titre\n978-2-07-061275-9,\"Titre trompeur, ignoré\"\n9780000000000,Livre absent\n"));

        var result = await service.ImportCsvAsync(
            Guid.NewGuid(),
            "lecteur",
            null,
            csv,
            CancellationToken.None);

        Assert.Equal(["978-2-07-061275-9", "9780000000000"], catalog.RequestedIsbns);
        Assert.Single(library.AddedBooks);
        Assert.Equal("Le Petit Prince", library.AddedBooks[0].Title);
        Assert.Equal(1, result.ImportedCount);
        Assert.Equal(0, result.AlreadyInLibraryCount);
        var missingBook = Assert.Single(result.NotFoundBooks);
        Assert.Equal("9780000000000", missingBook.Isbn);
        Assert.Equal(3, missingBook.RowNumber);
    }

    [Fact]
    public async Task ImportCsvAsync_ContinuesAfterGoogleBooksRequestFailureAndReportsPartialResult()
    {
        var catalog = new StubGoogleBooksService
        {
            FailedIsbn = "9780000000001"
        };
        var library = new StubBookService();
        var service = new BookImportService(catalog, library, NullLogger<BookImportService>.Instance);
        await using var csv = new MemoryStream(Encoding.UTF8.GetBytes(
            "code ISBN,titre\n9782070612759,Le Petit Prince\n9780000000001,Livre en erreur\n9780000000000,Livre absent\n"));

        var result = await service.ImportCsvAsync(
            Guid.NewGuid(),
            "lecteur",
            null,
            csv,
            CancellationToken.None);

        Assert.Equal(1, result.ImportedCount);
        Assert.Equal(["9782070612759", "9780000000001", "9780000000000"], catalog.RequestedIsbns);
        var failedBook = Assert.Single(result.FailedRows);
        Assert.Equal(3, failedBook.RowNumber);
        Assert.Equal("9780000000001", failedBook.Isbn);
        var missingBook = Assert.Single(result.NotFoundBooks);
        Assert.Equal(4, missingBook.RowNumber);
    }

    private sealed class StubGoogleBooksService : IGoogleBooksService
    {
        public List<string> RequestedIsbns { get; } = [];
        public string? FailedIsbn { get; init; }

        public Task<IReadOnlyList<BookSearchResult>> SearchAsync(
            string query,
            CancellationToken cancellationToken,
            string? language = "fr",
            int startIndex = 0) =>
            throw new NotImplementedException();

        public Task<BookSearchResult?> GetByIdAsync(
            string googleBooksId,
            CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<BookSearchResult?> GetByIsbnAsync(string isbn, CancellationToken cancellationToken)
        {
            RequestedIsbns.Add(isbn);
            if (isbn == FailedIsbn)
            {
                throw new HttpRequestException("Google Books is unavailable.");
            }

            return Task.FromResult<BookSearchResult?>(
                string.Concat(isbn.Where(char.IsAsciiDigit)) == "9782070612759"
                    ? new BookSearchResult(
                        "google-id",
                        "Le Petit Prince",
                        "Antoine de Saint-Exupéry",
                        "9782070612759",
                        "Gallimard",
                        1943,
                        null,
                        96,
                        null)
                    : null);
        }
    }

    private sealed class StubBookService : IBookService
    {
        public List<AddBookToLibraryRequest> AddedBooks { get; } = [];

        public Task<IReadOnlyList<RecentBookResponse>> GetRecentAsync(CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<IReadOnlyList<LibraryBookResponse>> GetLibraryAsync(
            Guid userId,
            CancellationToken cancellationToken) =>
            throw new NotImplementedException();

        public Task<AddBookToLibraryResponse> AddToLibraryAsync(
            Guid userId,
            string? username,
            string? email,
            AddBookToLibraryRequest request,
            CancellationToken cancellationToken)
        {
            AddedBooks.Add(request);
            return Task.FromResult(new AddBookToLibraryResponse(1, 1, false));
        }

        public Task<LibraryBookResponse?> UpdateLibraryBookAsync(
            Guid userId,
            int userBookId,
            UpdateLibraryBookRequest request,
            CancellationToken cancellationToken) =>
            throw new NotImplementedException();
    }

}
