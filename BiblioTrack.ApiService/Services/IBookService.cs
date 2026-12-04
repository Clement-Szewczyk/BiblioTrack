using BiblioTrack.Contracts;

namespace BiblioTrack.ApiService.Services;

public interface IBookService
{
    Task<IReadOnlyList<RecentBookResponse>> GetRecentAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<LibraryBookResponse>> GetLibraryAsync(
        Guid userId,
        CancellationToken cancellationToken);
    Task<AddBookToLibraryResponse> AddToLibraryAsync(
        Guid userId,
        string? username,
        string? email,
        AddBookToLibraryRequest request,
        CancellationToken cancellationToken);
    Task<LibraryBookResponse?> UpdateLibraryBookAsync(
        Guid userId,
        int userBookId,
        UpdateLibraryBookRequest request,
        CancellationToken cancellationToken);
}
