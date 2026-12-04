using BiblioTrack.Contracts;

namespace BiblioTrack.ApiService.Services;

public interface IGoogleBooksService
{
    Task<IReadOnlyList<BookSearchResult>> SearchAsync(
        string query,
        CancellationToken cancellationToken,
        string? language = "fr");
    Task<BookSearchResult?> GetByIdAsync(string googleBooksId, CancellationToken cancellationToken);
}
