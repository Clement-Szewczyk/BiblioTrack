using System.Security.Claims;
using BiblioTrack.ApiService.Services;
using BiblioTrack.Contracts;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace BiblioTrack.ApiService.Endpoints;

public static class AdminEndpoints
{
    public static WebApplication MapAdminEndpoints(this WebApplication app)
    {
        var admin = app.MapGroup("/api/admin")
            .WithTags("Admin")
            .RequireAuthorization(Policies.Admin);

        admin.MapGet("/users", async Task<Ok<IReadOnlyList<AdminUserResponse>>> (
            IUserAdminService service,
            CancellationToken cancellationToken) =>
            TypedResults.Ok(await service.GetUsersAsync(cancellationToken)))
            .WithName("GetAdminUsers")
            .WithSummary("Liste les comptes connus de l’application (rôle Admin requis)");

        admin.MapPut("/users/{userId:guid}/active", async Task<Results<
            Ok<AdminUserResponse>,
            BadRequest<ProblemDetails>,
            NotFound>> (
            Guid userId,
            SetUserActiveRequest request,
            ClaimsPrincipal principal,
            IUserAdminService service,
            CancellationToken cancellationToken) =>
        {
            if (!request.IsActive && principal.GetUserId() == userId)
            {
                return TypedResults.BadRequest(new ProblemDetails
                {
                    Title = "Action impossible",
                    Detail = "Vous ne pouvez pas désactiver votre propre compte.",
                    Status = StatusCodes.Status400BadRequest
                });
            }

            var user = await service.SetActiveAsync(userId, request.IsActive, cancellationToken);
            return user is null ? TypedResults.NotFound() : TypedResults.Ok(user);
        })
            .WithName("SetUserActive")
            .WithSummary("Active ou désactive un compte (rôle Admin requis)");

        return app;
    }
}
