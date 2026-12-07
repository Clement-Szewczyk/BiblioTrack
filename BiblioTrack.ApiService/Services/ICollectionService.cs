using BiblioTrack.Contracts;

namespace BiblioTrack.ApiService.Services;

public enum AddBookToCollectionResult
{
    Added,
    AlreadyPresent,
    NotFound
}

public interface ICollectionService
{
    Task<IReadOnlyList<CollectionResponse>> GetAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Creates a collection; returns null if the user already has one with this name.</summary>
    Task<CollectionResponse?> CreateAsync(
        Guid userId,
        string? username,
        CreateCollectionRequest request,
        CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid userId, int collectionId, CancellationToken cancellationToken);

    Task<AddBookToCollectionResult> AddBookAsync(
        Guid userId,
        int collectionId,
        int userBookId,
        CancellationToken cancellationToken);

    Task<bool> RemoveBookAsync(
        Guid userId,
        int collectionId,
        int userBookId,
        CancellationToken cancellationToken);
}
