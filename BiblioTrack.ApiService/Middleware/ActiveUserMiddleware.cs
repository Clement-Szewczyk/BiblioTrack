using BiblioTrack.ApiService.Data;
using BiblioTrack.ApiService.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BiblioTrack.ApiService.Middleware;

/// <summary>Rejects API calls made by an authenticated user whose account was disabled by an administrator.</summary>
public sealed class ActiveUserMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, BiblioTrackDbContext db)
    {
        if (context.User.Identity?.IsAuthenticated == true
            && context.Request.Path.StartsWithSegments("/api")
            && context.User.GetUserId() is { } userId
            && await db.Users.AsNoTracking().AnyAsync(
                user => user.Id == userId && !user.IsActive,
                context.RequestAborted))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(
                new ProblemDetails
                {
                    Title = "Compte désactivé",
                    Detail = "Ce compte a été désactivé par un administrateur.",
                    Status = StatusCodes.Status403Forbidden
                },
                context.RequestAborted);
            return;
        }

        await next(context);
    }
}
