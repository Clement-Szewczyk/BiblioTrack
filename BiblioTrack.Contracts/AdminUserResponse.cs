namespace BiblioTrack.Contracts;

/// <summary>Represents a user as seen by administrators.</summary>
public sealed record AdminUserResponse(
    Guid Id,
    string Username,
    string? Email,
    bool IsActive,
    DateTimeOffset CreatedAt,
    int BookCount);
