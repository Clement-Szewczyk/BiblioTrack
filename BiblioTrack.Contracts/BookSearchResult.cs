namespace BiblioTrack.Contracts;

/// <summary>Book metadata returned by the Google Books search.</summary>
public sealed record BookSearchResult(
    string GoogleBooksId,
    string Title,
    string Author,
    string? Isbn,
    string? Publisher,
    int? PublicationYear,
    string? CoverUrl,
    int? PageCount,
    string? Description);
