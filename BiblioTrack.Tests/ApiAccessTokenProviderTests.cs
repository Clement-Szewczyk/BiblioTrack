using System.Security.Claims;
using System.Text;
using BiblioTrack.Web.Services;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.Extensions.Options;

namespace BiblioTrack.Tests;

public sealed class ApiAccessTokenProviderTests
{
    [Fact]
    public async Task GetAccessTokenAsync_RefreshesAnExpiredToken()
    {
        var handler = new RefreshTokenHandler();
        var provider = CreateProvider(
            handler,
            DateTimeOffset.UtcNow.AddSeconds(-1));

        var accessToken = await provider.GetAccessTokenAsync();

        Assert.Equal("refreshed-access-token", accessToken);
        Assert.Equal(1, handler.RequestCount);
        Assert.Contains("refresh_token=refresh-token", handler.RequestBody);
    }

    [Fact]
    public async Task GetAccessTokenAsync_DoesNotRefreshAValidToken()
    {
        var handler = new RefreshTokenHandler();
        var provider = CreateProvider(
            handler,
            DateTimeOffset.UtcNow.AddMinutes(5));

        var accessToken = await provider.GetAccessTokenAsync();

        Assert.Equal("old-access-token", accessToken);
        Assert.Equal(0, handler.RequestCount);
    }

    private static ApiAccessTokenProvider CreateProvider(
        RefreshTokenHandler handler,
        DateTimeOffset expiresAt)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim("api_access_token", "old-access-token"),
            new Claim("api_refresh_token", "refresh-token"),
            new Claim("api_access_token_expires_at", expiresAt.ToString("O"))
        ],
        "Cookies");
        var authStateProvider = new TestAuthenticationStateProvider(new ClaimsPrincipal(identity));
        var options = new OpenIdConnectOptions
        {
            ClientId = "bibliotrack-web",
            ConfigurationManager = new TestConfigurationManager()
        };

        return new ApiAccessTokenProvider(
            authStateProvider,
            new TestHttpClientFactory(new HttpClient(handler)),
            new TestOptionsMonitor<OpenIdConnectOptions>(options));
    }

    private sealed class RefreshTokenHandler : HttpMessageHandler
    {
        public int RequestCount { get; private set; }
        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestCount++;
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"access_token":"refreshed-access-token","refresh_token":"new-refresh-token","expires_in":300}""",
                    Encoding.UTF8,
                    "application/json")
            };
        }
    }

    private sealed class TestAuthenticationStateProvider(ClaimsPrincipal user) : AuthenticationStateProvider
    {
        public override Task<AuthenticationState> GetAuthenticationStateAsync() =>
            Task.FromResult(new AuthenticationState(user));
    }

    private sealed class TestHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class TestConfigurationManager : IConfigurationManager<OpenIdConnectConfiguration>
    {
        public Task<OpenIdConnectConfiguration> GetConfigurationAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new OpenIdConnectConfiguration
            {
                TokenEndpoint = "https://identity.example/token"
            });

        public void RequestRefresh()
        {
        }
    }

    private sealed class TestOptionsMonitor<TOptions>(TOptions options) : IOptionsMonitor<TOptions>
        where TOptions : class
    {
        public TOptions CurrentValue => options;

        public TOptions Get(string? name) => options;

        public IDisposable? OnChange(Action<TOptions, string?> listener) => null;
    }
}
