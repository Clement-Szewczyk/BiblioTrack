namespace BiblioTrack.Contracts;

/// <summary>A book recently imported into the shared catalogue.</summary>
public sealed record RecentBookResponse(
    int Id,
    string Title,
    string Author,
    string? CoverUrl,
    DateTimeOffset ImportedAt);
