namespace BiblioTrack.Contracts;

/// <summary>Enables or disables a user account.</summary>
public sealed record SetUserActiveRequest
{
    public bool IsActive { get; init; }
}
