using System.Security.Claims;
using BiblioTrack.Web;
using BiblioTrack.Web.Components;
using BiblioTrack.Web.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddOutputCache();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthorization();
var dataProtectionKeysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
}

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
    })
    .AddCookie(options =>
    {
        options.Events.OnValidatePrincipal = context =>
        {
            var accessToken = context.Properties.GetTokenValue("access_token");
            if (context.Principal?.Identity is ClaimsIdentity identity)
            {
                var shouldRenew = SetClaim(identity, "api_access_token", accessToken)
                    | SetClaim(identity, "api_refresh_token", context.Properties.GetTokenValue("refresh_token"))
                    | SetClaim(identity, "api_access_token_expires_at", context.Properties.GetTokenValue("expires_at"));
                context.ShouldRenew = shouldRenew;
            }

            return Task.CompletedTask;
        };
    })
    .AddOpenIdConnect(options =>
    {
        options.Authority = builder.Configuration["Authentication:Authority"];
        options.ClientId = "bibliotrack-web";
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.UsePkce = true;
        options.PushedAuthorizationBehavior = PushedAuthorizationBehavior.Disable;
        options.SaveTokens = true;
        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add("bibliotrack-api-audience");
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.MapInboundClaims = false;
        options.TokenValidationParameters.NameClaimType = "sub";
        options.TokenValidationParameters.RoleClaimType = "roles";
    });

builder.Services.AddScoped<ApiAccessTokenProvider>();
builder.Services.AddHttpClient<BooksApiClient>(client => client.BaseAddress = new("http://apiservice"));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.UseOutputCache();

app.MapGet("/login", () =>
    Results.Challenge(
        new AuthenticationProperties { RedirectUri = "/" },
        [OpenIdConnectDefaults.AuthenticationScheme]));
app.MapPost("/logout", async (HttpContext context) =>
{
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    await context.SignOutAsync(
        OpenIdConnectDefaults.AuthenticationScheme,
        new Microsoft.AspNetCore.Authentication.AuthenticationProperties { RedirectUri = "/" });
}).RequireAuthorization();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapDefaultEndpoints();

app.Run();

static bool SetClaim(ClaimsIdentity identity, string claimType, string? value)
{
    var claims = identity.FindAll(claimType).ToList();
    if ((claims.Count == 0 && string.IsNullOrWhiteSpace(value))
        || (claims.Count == 1 && claims[0].Value == value))
    {
        return false;
    }

    foreach (var claim in claims)
    {
        identity.RemoveClaim(claim);
    }

    if (!string.IsNullOrWhiteSpace(value))
    {
        identity.AddClaim(new Claim(claimType, value));
    }

    return true;
}
