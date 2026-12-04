using System.Security.Claims;
using BiblioTrack.ApiService.Services;
using BiblioTrack.Contracts;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace BiblioTrack.ApiService.Endpoints;

public static class LibraryEndpoints
{
    public static WebApplication MapLibraryEndpoints(this WebApplication app)
    {
        app.MapGet("/api/library/books", async Task<Results<
            Ok<IReadOnlyList<LibraryBookResponse>>,
            UnauthorizedHttpResult>> (
            ClaimsPrincipal principal,
            IBookService service,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
        {
            var logger = loggerFactory.CreateLogger("LibraryEndpoints");
            var userId = GetUserId(principal, logger);
            if (userId is null)
            {
                return TypedResults.Unauthorized();
            }

            var books = await service.GetLibraryAsync(userId.Value, cancellationToken);
            return TypedResults.Ok<IReadOnlyList<LibraryBookResponse>>(books);
        })
            .RequireAuthorization()
            .WithName("GetUserLibrary")
            .WithSummary("Récupère la bibliothèque de l’utilisateur connecté")
            .WithDescription("Retourne les livres associés au compte authentifié, avec leur statut et leur progression.")
            .Produces<IReadOnlyList<LibraryBookResponse>>()
            .Produces(StatusCodes.Status401Unauthorized);

        app.MapPost("/api/library/books", async Task<Results<
            Ok<AddBookToLibraryResponse>,
            UnauthorizedHttpResult,
            BadRequest<ProblemDetails>>> (
            AddBookToLibraryRequest request,
            ClaimsPrincipal principal,
            IBookService service,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
        {
            var logger = loggerFactory.CreateLogger("LibraryEndpoints");
            var userId = GetUserId(principal, logger);
            if (userId is null)
            {
                return TypedResults.Unauthorized();
            }

            var email = principal.FindFirstValue("email");
            if (email?.Length > 320)
            {
                return TypedResults.BadRequest(new ProblemDetails
                {
                    Title = "Adresse e-mail invalide",
                    Detail = "L'adresse e-mail du compte dépasse la longueur autorisée.",
                    Status = StatusCodes.Status400BadRequest
                });
            }

            var username = principal.FindFirstValue("preferred_username")
                ?? principal.FindFirstValue(ClaimTypes.Name);
            if (username?.Length > 100)
            {
                username = username[..100];
            }

            var result = await service.AddToLibraryAsync(
                userId.Value,
                username,
                email,
                request,
                cancellationToken);
            return TypedResults.Ok(result);
        })
            .RequireAuthorization()
            .WithName("AddBookToLibrary")
            .WithSummary("Ajoute un résultat Google Books à la bibliothèque")
            .WithDescription("Importe l’ouvrage dans le catalogue partagé si nécessaire, puis l’ajoute à la bibliothèque de l’utilisateur connecté.")
            .Produces<AddBookToLibraryResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized);

        app.MapPut("/api/library/books/{userBookId:int}", async Task<Results<
            Ok<LibraryBookResponse>,
            BadRequest<ProblemDetails>,
            NotFound,
            UnauthorizedHttpResult>> (
            int userBookId,
            UpdateLibraryBookRequest request,
            ClaimsPrincipal principal,
            IBookService service,
            ILoggerFactory loggerFactory,
            CancellationToken cancellationToken) =>
        {
            var logger = loggerFactory.CreateLogger("LibraryEndpoints");
            var userId = GetUserId(principal, logger);
            if (userId is null)
            {
                return TypedResults.Unauthorized();
            }

            if (request.CurrentPage > request.TotalPages)
            {
                return TypedResults.BadRequest(new ProblemDetails
                {
                    Title = "Progression invalide",
                    Detail = "La page actuelle ne peut pas dépasser le nombre total de pages.",
                    Status = StatusCodes.Status400BadRequest
                });
            }

            var book = await service.UpdateLibraryBookAsync(
                userId.Value,
                userBookId,
                request,
                cancellationToken);
            return book is null ? TypedResults.NotFound() : TypedResults.Ok(book);
        })
            .RequireAuthorization()
            .WithName("UpdateLibraryBook")
            .WithSummary("Met à jour le suivi d’un livre de la bibliothèque")
            .WithDescription("Modifie le statut de lecture, la progression, la note et l’avis d’un livre appartenant à l’utilisateur connecté.")
            .Produces<LibraryBookResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status401Unauthorized);

        return app;
    }

    private static Guid? GetUserId(ClaimsPrincipal principal, ILogger logger)
    {
        var subject = principal.FindFirstValue("sub")
            ?? principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("preferred_username")
            ?? principal.FindFirstValue(ClaimTypes.Name);
        if (string.IsNullOrWhiteSpace(subject))
        {
            logger.LogWarning(
                "Authenticated API principal has no usable identity claim. Claim types: {ClaimTypes}",
                string.Join(", ", principal.Claims.Select(claim => claim.Type).Distinct()));
            return null;
        }

        return UserIdMapper.FromSubject(subject);
    }
}
