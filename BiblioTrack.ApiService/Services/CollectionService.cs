using BiblioTrack.ApiService.Data;
using BiblioTrack.ApiService.Data.Entities;
using BiblioTrack.Contracts;
using Microsoft.EntityFrameworkCore;

namespace BiblioTrack.ApiService.Services;

public sealed class CollectionService(BiblioTrackDbContext db) : ICollectionService
{
    public async Task<IReadOnlyList<CollectionResponse>> GetAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await db.Collections
            .AsNoTracking()
            .Where(collection => collection.UserId == userId)
            .OrderBy(collection => collection.Name)
            .Select(collection => new CollectionResponse(
                collection.Id,
                collection.Name,
                collection.Description,
                collection.CollectionBooks
                    .OrderBy(link => link.AddedAt)
                    .Select(link => new CollectionBookResponse(
                        link.UserBookId,
                        link.UserBook.Book.Title,
                        link.UserBook.Book.Author,
                        link.UserBook.Book.CoverUrl))
                    .ToList(),
                collection.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<CollectionResponse?> CreateAsync(
        Guid userId,
        string? username,
        CreateCollectionRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var alreadyExists = await db.Collections.AnyAsync(
            collection => collection.UserId == userId && collection.Name == name,
            cancellationToken);
        if (alreadyExists)
        {
            return null;
        }

        // The user row is created lazily (first library add or first collection).
        if (!await db.Users.AnyAsync(user => user.Id == userId, cancellationToken))
        {
            db.Users.Add(new User { Id = userId, Username = username ?? userId.ToString("D") });
        }

        var collection = new Collection
        {
            UserId = userId,
            Name = name,
            Description = string.IsNullOrWhiteSpace(request.Description)
                ? null
                : request.Description.Trim()
        };
        db.Collections.Add(collection);
        await db.SaveChangesAsync(cancellationToken);

        return new CollectionResponse(collection.Id, collection.Name, collection.Description, [], collection.CreatedAt);
    }

    public async Task<bool> DeleteAsync(Guid userId, int collectionId, CancellationToken cancellationToken)
    {
        var collection = await db.Collections.SingleOrDefaultAsync(
            candidate => candidate.Id == collectionId && candidate.UserId == userId,
            cancellationToken);
        if (collection is null)
        {
            return false;
        }

        db.Collections.Remove(collection);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<AddBookToCollectionResult> AddBookAsync(
        Guid userId,
        int collectionId,
        int userBookId,
        CancellationToken cancellationToken)
    {
        var ownsCollection = await db.Collections.AnyAsync(
            collection => collection.Id == collectionId && collection.UserId == userId,
            cancellationToken);
        var ownsBook = await db.UserBooks.AnyAsync(
            userBook => userBook.Id == userBookId && userBook.UserId == userId,
            cancellationToken);
        if (!ownsCollection || !ownsBook)
        {
            return AddBookToCollectionResult.NotFound;
        }

        var alreadyPresent = await db.CollectionBooks.AnyAsync(
            link => link.CollectionId == collectionId && link.UserBookId == userBookId,
            cancellationToken);
        if (alreadyPresent)
        {
            return AddBookToCollectionResult.AlreadyPresent;
        }

        db.CollectionBooks.Add(new CollectionBook { CollectionId = collectionId, UserBookId = userBookId });
        await db.SaveChangesAsync(cancellationToken);
        return AddBookToCollectionResult.Added;
    }

    public async Task<bool> RemoveBookAsync(
        Guid userId,
        int collectionId,
        int userBookId,
        CancellationToken cancellationToken)
    {
        var link = await db.CollectionBooks.SingleOrDefaultAsync(
            candidate => candidate.CollectionId == collectionId
                && candidate.UserBookId == userBookId
                && candidate.Collection.UserId == userId,
            cancellationToken);
        if (link is null)
        {
            return false;
        }

        db.CollectionBooks.Remove(link);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
