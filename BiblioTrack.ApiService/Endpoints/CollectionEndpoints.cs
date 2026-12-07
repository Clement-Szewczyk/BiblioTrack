using System.Security.Claims;
using BiblioTrack.ApiService.Services;
using BiblioTrack.Contracts;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace BiblioTrack.ApiService.Endpoints;

public static class CollectionEndpoints
{
    public static WebApplication MapCollectionEndpoints(this WebApplication app)
    {
        var collections = app.MapGroup("/api/collections")
            .WithTags("Collections")
            .RequireAuthorization();

        collections.MapGet("/", async Task<Results<Ok<IReadOnlyList<CollectionResponse>>, UnauthorizedHttpResult>> (
            ClaimsPrincipal principal,
            ICollectionService service,
            CancellationToken cancellationToken) =>
        {
            if (principal.GetUserId() is not { } userId)
            {
                return TypedResults.Unauthorized();
            }

            return TypedResults.Ok(await service.GetAsync(userId, cancellationToken));
        })
            .WithName("GetCollections")
            .WithSummary("Liste les collections de l’utilisateur connecté");

        collections.MapPost("/", async Task<Results<
            Created<CollectionResponse>,
            Conflict<ProblemDetails>,
            UnauthorizedHttpResult>> (
            CreateCollectionRequest request,
            ClaimsPrincipal principal,
            ICollectionService service,
            CancellationToken cancellationToken) =>
        {
            if (principal.GetUserId() is not { } userId)
            {
                return TypedResults.Unauthorized();
            }

            var created = await service.CreateAsync(userId, principal.GetUsername(), request, cancellationToken);
            if (created is null)
            {
                return TypedResults.Conflict(new ProblemDetails
                {
                    Title = "Collection existante",
                    Detail = "Vous possédez déjà une collection portant ce nom.",
                    Status = StatusCodes.Status409Conflict
                });
            }

            return TypedResults.Created($"/api/collections/{created.Id}", created);
        })
            .WithName("CreateCollection")
            .WithSummary("Crée une collection");

        collections.MapDelete("/{collectionId:int}", async Task<Results<NoContent, NotFound, UnauthorizedHttpResult>> (
            int collectionId,
            ClaimsPrincipal principal,
            ICollectionService service,
            CancellationToken cancellationToken) =>
        {
            if (principal.GetUserId() is not { } userId)
            {
                return TypedResults.Unauthorized();
            }

            return await service.DeleteAsync(userId, collectionId, cancellationToken)
                ? TypedResults.NoContent()
                : TypedResults.NotFound();
        })
            .WithName("DeleteCollection")
            .WithSummary("Supprime une collection (les livres restent dans la bibliothèque)");

        collections.MapPost("/{collectionId:int}/books", async Task<Results<
            NoContent,
            Conflict,
            NotFound,
            UnauthorizedHttpResult>> (
            int collectionId,
            AddBookToCollectionRequest request,
            ClaimsPrincipal principal,
            ICollectionService service,
            CancellationToken cancellationToken) =>
        {
            if (principal.GetUserId() is not { } userId)
            {
                return TypedResults.Unauthorized();
            }

            var result = await service.AddBookAsync(userId, collectionId, request.UserBookId, cancellationToken);
            if (result == AddBookToCollectionResult.NotFound)
            {
                return TypedResults.NotFound();
            }

            if (result == AddBookToCollectionResult.AlreadyPresent)
            {
                return TypedResults.Conflict();
            }

            return TypedResults.NoContent();
        })
            .WithName("AddBookToCollection")
            .WithSummary("Ajoute un livre de la bibliothèque à une collection");

        collections.MapDelete("/{collectionId:int}/books/{userBookId:int}", async Task<Results<
            NoContent,
            NotFound,
            UnauthorizedHttpResult>> (
            int collectionId,
            int userBookId,
            ClaimsPrincipal principal,
            ICollectionService service,
            CancellationToken cancellationToken) =>
        {
            if (principal.GetUserId() is not { } userId)
            {
                return TypedResults.Unauthorized();
            }

            return await service.RemoveBookAsync(userId, collectionId, userBookId, cancellationToken)
                ? TypedResults.NoContent()
                : TypedResults.NotFound();
        })
            .WithName("RemoveBookFromCollection")
            .WithSummary("Retire un livre d’une collection");

        return app;
    }
}
