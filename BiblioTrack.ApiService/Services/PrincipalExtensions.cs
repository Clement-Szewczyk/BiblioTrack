using System.Security.Claims;

namespace BiblioTrack.ApiService.Services;

public static class PrincipalExtensions
{
    /// <summary>Returns the stable identifier of the authenticated user, or null if the token has none.</summary>
    public static Guid? GetUserId(this ClaimsPrincipal principal)
    {
        var subject = principal.FindFirstValue("sub")
            ?? principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("preferred_username")
            ?? principal.FindFirstValue(ClaimTypes.Name);
        return string.IsNullOrWhiteSpace(subject) ? null : UserIdMapper.FromSubject(subject);
    }

    /// <summary>Returns the username from the token, truncated to the database column length.</summary>
    public static string? GetUsername(this ClaimsPrincipal principal)
    {
        var username = principal.FindFirstValue("preferred_username")
            ?? principal.FindFirstValue(ClaimTypes.Name);
        return username?.Length > 100 ? username[..100] : username;
    }
}
