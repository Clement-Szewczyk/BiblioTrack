using BiblioTrack.Contracts;

namespace BiblioTrack.ApiService.Services;

public interface IGoogleBooksService
{
    Task<IReadOnlyList<BookSearchResult>> SearchAsync(
        string query,
        CancellationToken cancellationToken,
        string? language = "fr",
        int startIndex = 0);
    Task<BookSearchResult?> GetByIdAsync(string googleBooksId, CancellationToken cancellationToken);
    Task<BookSearchResult?> GetByIsbnAsync(string isbn, CancellationToken cancellationToken);
}
