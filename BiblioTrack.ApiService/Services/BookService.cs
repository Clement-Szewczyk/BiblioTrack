using BiblioTrack.ApiService.Data;
using BiblioTrack.Contracts;
using Microsoft.EntityFrameworkCore;

namespace BiblioTrack.ApiService.Services;

public sealed class BookService(BiblioTrackDbContext db) : IBookService
{
    public async Task<IReadOnlyList<RecentBookResponse>> GetRecentAsync(CancellationToken cancellationToken)
    {
        return await db.Books
            .AsNoTracking()
            .OrderByDescending(book => book.ImportedAt)
            .Take(8)
            .Select(book => new RecentBookResponse(
                book.Id,
                book.Title,
                book.Author,
                book.CoverUrl,
                book.ImportedAt))
            .ToListAsync(cancellationToken);
    }
}
