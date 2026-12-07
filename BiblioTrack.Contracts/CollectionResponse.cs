namespace BiblioTrack.Contracts;

/// <summary>Represents a book inside a user's collection.</summary>
public sealed record CollectionBookResponse(
    int UserBookId,
    string Title,
    string Author,
    string? CoverUrl);

/// <summary>Represents a user's collection with the books it contains.</summary>
public sealed record CollectionResponse(
    int Id,
    string Name,
    string? Description,
    IReadOnlyList<CollectionBookResponse> Books,
    DateTimeOffset CreatedAt);
