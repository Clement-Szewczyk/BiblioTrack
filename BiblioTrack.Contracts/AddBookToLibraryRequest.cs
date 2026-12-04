using System.ComponentModel.DataAnnotations;

namespace BiblioTrack.Contracts;

/// <summary>Book metadata used to add a Google Books result to a user's library.</summary>
public sealed record AddBookToLibraryRequest
{
    [Required, StringLength(100)]
    public required string GoogleBooksId { get; init; }

    [Required, StringLength(500)]
    public required string Title { get; init; }

    [Required, StringLength(500)]
    public required string Author { get; init; }

    [StringLength(20)]
    public string? Isbn { get; init; }

    [StringLength(300)]
    public string? Publisher { get; init; }

    public int? PublicationYear { get; init; }

    [StringLength(2000)]
    public string? CoverUrl { get; init; }

    [Range(1, 1000000)]
    public int? PageCount { get; init; }
}
