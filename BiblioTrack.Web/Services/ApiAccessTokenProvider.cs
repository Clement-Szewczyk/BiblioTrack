using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace BiblioTrack.Web.Services;

public sealed class ApiAccessTokenProvider(
    AuthenticationStateProvider authenticationStateProvider,
    IHttpClientFactory httpClientFactory,
    IOptionsMonitor<OpenIdConnectOptions> openIdConnectOptions)
{
    private static readonly TimeSpan RefreshBeforeExpiry = TimeSpan.FromMinutes(1);
    private readonly SemaphoreSlim refreshLock = new(1, 1);
    private string? originalAccessToken;
    private string? accessToken;
    private string? refreshToken;
    private DateTimeOffset? expiresAt;

    public async Task<string?> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
        var userAccessToken = user.FindFirst("api_access_token")?.Value;
        if (string.IsNullOrWhiteSpace(userAccessToken))
        {
            return null;
        }

        var userRefreshToken = user.FindFirst("api_refresh_token")?.Value;
        var userExpiry = DateTimeOffset.TryParse(
            user.FindFirst("api_access_token_expires_at")?.Value,
            out var parsedExpiry)
            ? parsedExpiry
            : (DateTimeOffset?)null;

        if (originalAccessToken != userAccessToken)
        {
            originalAccessToken = userAccessToken;
            accessToken = userAccessToken;
            refreshToken = userRefreshToken;
            expiresAt = userExpiry;
        }

        if (expiresAt is null || expiresAt > DateTimeOffset.UtcNow + RefreshBeforeExpiry)
        {
            return accessToken;
        }

        await refreshLock.WaitAsync(cancellationToken);
        try
        {
            if (expiresAt is null || expiresAt > DateTimeOffset.UtcNow + RefreshBeforeExpiry)
            {
                return accessToken;
            }

            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                throw new HttpRequestException(
                    "The access token expired and no refresh token is available.",
                    null,
                    HttpStatusCode.Unauthorized);
            }

            await RefreshAsync(cancellationToken);
            return accessToken;
        }
        finally
        {
            refreshLock.Release();
        }
    }

    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var options = openIdConnectOptions.Get(OpenIdConnectDefaults.AuthenticationScheme);
        var configurationManager = options.ConfigurationManager
            ?? throw new InvalidOperationException("OpenID Connect configuration is unavailable.");
        var configuration = await configurationManager.GetConfigurationAsync(cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Post, configuration.TokenEndpoint)
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = options.ClientId!,
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = refreshToken!
            })
        };
        using var client = httpClientFactory.CreateClient();
        using var response = await client.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadFromJsonAsync<TokenError>(cancellationToken);
            if (error?.Error == "invalid_grant")
            {
                throw new HttpRequestException(
                    "The identity provider rejected the refresh token.",
                    null,
                    HttpStatusCode.Unauthorized);
            }

            response.EnsureSuccessStatusCode();
        }

        var tokens = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken)
            ?? throw new System.Text.Json.JsonException("The identity provider returned an empty token response.");
        if (string.IsNullOrWhiteSpace(tokens.AccessToken) || tokens.ExpiresIn <= 0)
        {
            throw new System.Text.Json.JsonException("The identity provider returned an invalid token response.");
        }

        accessToken = tokens.AccessToken;
        refreshToken = string.IsNullOrWhiteSpace(tokens.RefreshToken) ? refreshToken : tokens.RefreshToken;
        expiresAt = DateTimeOffset.UtcNow.AddSeconds(tokens.ExpiresIn);
    }

    private sealed class TokenResponse
    {
        [JsonPropertyName("access_token")]
        public string? AccessToken { get; init; }

        [JsonPropertyName("refresh_token")]
        public string? RefreshToken { get; init; }

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; init; }
    }

    private sealed class TokenError
    {
        [JsonPropertyName("error")]
        public string? Error { get; init; }
    }
}
