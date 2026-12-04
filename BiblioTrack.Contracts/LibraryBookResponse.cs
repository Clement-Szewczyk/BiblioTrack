namespace BiblioTrack.Contracts;

/// <summary>Represents a book in the authenticated user's library.</summary>
public sealed record LibraryBookResponse(
    int UserBookId,
    int BookId,
    string? GoogleBooksId,
    string Title,
    string Author,
    string? CoverUrl,
    string Status,
    int CurrentPage,
    int TotalPages,
    int? Rating,
    string? Review,
    DateTimeOffset UpdatedAt);
