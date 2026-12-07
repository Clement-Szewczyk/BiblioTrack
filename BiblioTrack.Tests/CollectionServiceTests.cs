using BiblioTrack.ApiService.Data;
using BiblioTrack.ApiService.Data.Entities;
using BiblioTrack.ApiService.Services;
using BiblioTrack.Contracts;
using Microsoft.EntityFrameworkCore;

namespace BiblioTrack.Tests;

public sealed class CollectionServiceTests
{
    private static BiblioTrackDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<BiblioTrackDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static async Task<int> SeedUserBookAsync(BiblioTrackDbContext db, Guid userId)
    {
        var userBook = new UserBook
        {
            User = new User { Id = userId, Username = "reader" },
            Book = new Book { Title = "Dune", Author = "Frank Herbert" }
        };
        db.UserBooks.Add(userBook);
        await db.SaveChangesAsync();
        return userBook.Id;
    }

    [Fact]
    public async Task CreateAsync_CreatesTheUserAndTheCollection()
    {
        await using var db = CreateDb();
        var service = new CollectionService(db);
        var userId = Guid.NewGuid();

        var created = await service.CreateAsync(
            userId, "reader", new CreateCollectionRequest { Name = "  Science-fiction  " }, CancellationToken.None);

        Assert.NotNull(created);
        Assert.Equal("Science-fiction", created.Name);
        Assert.Single(db.Users);
        Assert.Single(db.Collections);
    }

    [Fact]
    public async Task CreateAsync_ReturnsNullWhenTheNameAlreadyExists()
    {
        await using var db = CreateDb();
        var service = new CollectionService(db);
        var userId = Guid.NewGuid();
        var request = new CreateCollectionRequest { Name = "À lire cet été" };

        await service.CreateAsync(userId, "reader", request, CancellationToken.None);
        var duplicate = await service.CreateAsync(userId, "reader", request, CancellationToken.None);

        Assert.Null(duplicate);
        Assert.Single(db.Collections);
    }

    [Fact]
    public async Task AddBookAsync_AddsTheBookThenReportsDuplicates()
    {
        await using var db = CreateDb();
        var service = new CollectionService(db);
        var userId = Guid.NewGuid();
        var userBookId = await SeedUserBookAsync(db, userId);
        var collection = await service.CreateAsync(
            userId, "reader", new CreateCollectionRequest { Name = "Favoris" }, CancellationToken.None);

        var first = await service.AddBookAsync(userId, collection!.Id, userBookId, CancellationToken.None);
        var second = await service.AddBookAsync(userId, collection.Id, userBookId, CancellationToken.None);

        Assert.Equal(AddBookToCollectionResult.Added, first);
        Assert.Equal(AddBookToCollectionResult.AlreadyPresent, second);
        Assert.Single(db.CollectionBooks);
    }

    [Fact]
    public async Task AddBookAsync_RefusesACollectionOwnedByAnotherUser()
    {
        await using var db = CreateDb();
        var service = new CollectionService(db);
        var owner = Guid.NewGuid();
        var intruder = Guid.NewGuid();
        var userBookId = await SeedUserBookAsync(db, owner);
        var collection = await service.CreateAsync(
            owner, "owner", new CreateCollectionRequest { Name = "Privée" }, CancellationToken.None);

        var result = await service.AddBookAsync(intruder, collection!.Id, userBookId, CancellationToken.None);

        Assert.Equal(AddBookToCollectionResult.NotFound, result);
        Assert.Empty(db.CollectionBooks);
    }
}
