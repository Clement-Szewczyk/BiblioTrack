using System.ComponentModel.DataAnnotations;

namespace BiblioTrack.Contracts;

/// <summary>Updates a book's reading status, progress, rating, and review.</summary>
public sealed record UpdateLibraryBookRequest
{
    [Required, RegularExpression("^(ToRead|Reading|Finished|Abandoned)$")]
    public required string Status { get; init; }

    [Range(0, 1000000)]
    public int CurrentPage { get; init; }

    [Range(0, 1000000)]
    public int TotalPages { get; init; }

    [Range(1, 5)]
    public int? Rating { get; init; }

    [StringLength(4000)]
    public string? Review { get; init; }
}
