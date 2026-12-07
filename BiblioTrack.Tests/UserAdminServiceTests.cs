using BiblioTrack.ApiService.Data;
using BiblioTrack.ApiService.Data.Entities;
using BiblioTrack.ApiService.Services;
using Microsoft.EntityFrameworkCore;

namespace BiblioTrack.Tests;

public sealed class UserAdminServiceTests
{
    private static BiblioTrackDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<BiblioTrackDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    [Fact]
    public async Task SetActiveAsync_DisablesThenEnablesAnExistingUser()
    {
        await using var db = CreateDb();
        var userId = Guid.NewGuid();
        db.Users.Add(new User { Id = userId, Username = "reader" });
        await db.SaveChangesAsync();
        var service = new UserAdminService(db);

        var disabled = await service.SetActiveAsync(userId, false, CancellationToken.None);
        var enabled = await service.SetActiveAsync(userId, true, CancellationToken.None);

        Assert.False(disabled!.IsActive);
        Assert.True(enabled!.IsActive);
    }

    [Fact]
    public async Task SetActiveAsync_ReturnsNullForAnUnknownUser()
    {
        await using var db = CreateDb();
        var service = new UserAdminService(db);

        Assert.Null(await service.SetActiveAsync(Guid.NewGuid(), false, CancellationToken.None));
    }

    [Fact]
    public async Task GetUsersAsync_ReturnsUsersWithTheirBookCount()
    {
        await using var db = CreateDb();
        var user = new User { Id = Guid.NewGuid(), Username = "reader" };
        db.UserBooks.Add(new UserBook { User = user, Book = new Book { Title = "Dune", Author = "Frank Herbert" } });
        await db.SaveChangesAsync();
        var service = new UserAdminService(db);

        var users = await service.GetUsersAsync(CancellationToken.None);

        var result = Assert.Single(users);
        Assert.Equal(1, result.BookCount);
    }
}
