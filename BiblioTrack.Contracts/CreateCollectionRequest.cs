using System.ComponentModel.DataAnnotations;

namespace BiblioTrack.Contracts;

/// <summary>Creates a new collection for the authenticated user.</summary>
public sealed record CreateCollectionRequest
{
    [Required, StringLength(100), RegularExpression(@".*\S.*")]
    public required string Name { get; init; }

    [StringLength(1000)]
    public string? Description { get; init; }
}
