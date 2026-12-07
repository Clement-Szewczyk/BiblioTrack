using System.ComponentModel.DataAnnotations;

namespace BiblioTrack.Contracts;

/// <summary>Adds a book from the user's library to a collection.</summary>
public sealed record AddBookToCollectionRequest
{
    [Range(1, int.MaxValue)]
    public int UserBookId { get; init; }
}
