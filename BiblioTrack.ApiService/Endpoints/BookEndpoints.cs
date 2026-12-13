using BiblioTrack.Contracts;
using BiblioTrack.ApiService.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace BiblioTrack.ApiService.Endpoints;

public static class BookEndpoints
{
    public static WebApplication MapBookEndpoints(this WebApplication app)
    {
        var books = app.MapGroup("/api/books").WithTags("Books");

        books.MapGet("/search", async Task<Results<Ok<IReadOnlyList<BookSearchResult>>, BadRequest<ProblemDetails>>> (
            string? query,
            IGoogleBooksService catalog,
            CancellationToken cancellationToken,
            string? language = "fr",
            int startIndex = 0) =>
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return TypedResults.BadRequest(new ProblemDetails
                {
                    Title = "Requête invalide",
                    Detail = "Le paramètre query ne peut pas être vide.",
                    Status = StatusCodes.Status400BadRequest
                });
            }

            var results = await catalog.SearchAsync(query.Trim(), cancellationToken, language, startIndex);
            return TypedResults.Ok(results);
        })
            .WithName("SearchGoogleBooks")
            .WithSummary("Recherche dans Google Books")
            .WithDescription("Recherche des ouvrages par titre ou auteur via l’API Google Books, avec un filtre de langue facultatif.")
            .Produces<IReadOnlyList<BookSearchResult>>()
            .ProducesProblem(StatusCodes.Status400BadRequest);

        books.MapGet("/{googleBooksId}", async Task<Results<Ok<BookSearchResult>, NotFound>> (
            string googleBooksId,
            IGoogleBooksService catalog,
            CancellationToken cancellationToken) =>
        {
            var book = await catalog.GetByIdAsync(googleBooksId, cancellationToken);
            return book is null ? TypedResults.NotFound() : TypedResults.Ok(book);
        })
            .WithName("GetGoogleBook")
            .WithSummary("Récupère les détails d’un ouvrage Google Books")
            .WithDescription("Retourne les métadonnées Google Books d’un ouvrage, dont son nombre total de pages.")
            .Produces<BookSearchResult>()
            .Produces(StatusCodes.Status404NotFound);

        books.MapGet("/recent", async Task<Ok<IReadOnlyList<RecentBookResponse>>> (
            IBookService service,
            CancellationToken cancellationToken) =>
        {
            var recent = await service.GetRecentAsync(cancellationToken);
            return TypedResults.Ok<IReadOnlyList<RecentBookResponse>>(recent);
        })
            .WithName("GetRecentBooks")
            .WithSummary("Récupère les derniers ouvrages importés")
            .WithDescription("Retourne les huit derniers ouvrages ajoutés au catalogue partagé.")
            .Produces<IReadOnlyList<RecentBookResponse>>();

        return app;
    }
}
