namespace BiblioTrack.Contracts;

/// <summary>Identifies a book added to a user's library.</summary>
public sealed record AddBookToLibraryResponse(int UserBookId, int BookId, bool AlreadyInLibrary);
