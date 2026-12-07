using BiblioTrack.ApiService.Data;
using BiblioTrack.Contracts;
using Microsoft.EntityFrameworkCore;

namespace BiblioTrack.ApiService.Services;

public sealed class UserAdminService(BiblioTrackDbContext db) : IUserAdminService
{
    public async Task<IReadOnlyList<AdminUserResponse>> GetUsersAsync(CancellationToken cancellationToken)
    {
        return await db.Users
            .AsNoTracking()
            .OrderBy(user => user.Username)
            .Select(user => new AdminUserResponse(
                user.Id,
                user.Username,
                user.Email,
                user.IsActive,
                user.CreatedAt,
                user.UserBooks.Count))
            .ToListAsync(cancellationToken);
    }

    public async Task<AdminUserResponse?> SetActiveAsync(
        Guid userId,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var user = await db.Users.SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (user is null)
        {
            return null;
        }

        user.IsActive = isActive;
        await db.SaveChangesAsync(cancellationToken);

        var bookCount = await db.UserBooks.CountAsync(userBook => userBook.UserId == userId, cancellationToken);
        return new AdminUserResponse(user.Id, user.Username, user.Email, user.IsActive, user.CreatedAt, bookCount);
    }
}
