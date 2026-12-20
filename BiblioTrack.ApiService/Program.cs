using BiblioTrack.ApiService.Data;
using BiblioTrack.ApiService.Endpoints;
using BiblioTrack.ApiService.Middleware;
using BiblioTrack.ApiService.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddValidation();
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = builder.Configuration["Authentication:Authority"];
        options.Audience = "bibliotrack-api";
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.MapInboundClaims = false;
        options.TokenValidationParameters.RoleClaimType = "roles";
        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                var logger = context.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("JwtBearer");
                logger.LogWarning(context.Exception, "API bearer-token validation failed.");
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.Admin, policy => policy.RequireAuthenticatedUser().RequireRole("Admin"));
builder.Services.AddDbContext<BiblioTrackDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("bibliotrack")));
builder.Services.AddScoped<IBookService, BookService>();
builder.Services.AddScoped<IBookImportService, BookImportService>();
builder.Services.AddScoped<ICollectionService, CollectionService>();
builder.Services.AddScoped<IUserAdminService, UserAdminService>();
builder.Services.AddHttpClient<IGoogleBooksService, GoogleBooksService>(client =>
{
    client.DefaultRequestHeaders.UserAgent.ParseAdd("BiblioTrack/1.0");
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<ActiveUserMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<BiblioTrackDbContext>();
    await db.Database.MigrateAsync();
}

app.MapGet("/", () => TypedResults.Ok(new { name = "BiblioTrack API", status = "ready" }));
app.MapBookEndpoints();
app.MapLibraryEndpoints();
app.MapCollectionEndpoints();
app.MapAdminEndpoints();
app.MapDefaultEndpoints();

app.Run();
