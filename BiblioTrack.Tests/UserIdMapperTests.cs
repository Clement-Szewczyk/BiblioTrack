using System.Security.Claims;
using BiblioTrack.ApiService.Services;

namespace BiblioTrack.Tests;

public sealed class UserIdMapperTests
{
    [Fact]
    public void FromSubject_PreservesGuidSubjects()
    {
        var expected = Guid.NewGuid();

        Assert.Equal(expected, UserIdMapper.FromSubject(expected.ToString("D")));
    }

    [Fact]
    public void FromSubject_MapsOpaqueSubjectsDeterministically()
    {
        const string subject = "keycloak-user-subject";

        var first = UserIdMapper.FromSubject(subject);
        var second = UserIdMapper.FromSubject(subject);

        Assert.NotEqual(Guid.Empty, first);
        Assert.Equal(first, second);
        Assert.NotEqual(first, UserIdMapper.FromSubject("another-user"));
    }

    [Fact]
    public void GetUserId_FallsBackToPreferredUsernameWhenSubjectIsMissing()
    {
        const string username = "reader";
        var principal = new ClaimsPrincipal(
            new ClaimsIdentity([new Claim("preferred_username", username)], "Bearer"));

        Assert.Equal(UserIdMapper.FromSubject(username), principal.GetUserId());
    }
}
