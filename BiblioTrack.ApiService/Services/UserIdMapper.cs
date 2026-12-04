using System.Security.Cryptography;
using System.Text;

namespace BiblioTrack.ApiService.Services;

public static class UserIdMapper
{
    public static Guid FromSubject(string subject)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);

        if (Guid.TryParse(subject, out var userId))
        {
            return userId;
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(subject));
        return new Guid(hash.AsSpan(0, 16));
    }
}
