using System.Data;
using BiblioTrack.ApiService.Data;
using BiblioTrack.ApiService.Data.Entities;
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

    public async Task<IReadOnlyList<LibraryBookResponse>> GetLibraryAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await db.UserBooks
            .AsNoTracking()
            .Where(userBook => userBook.UserId == userId)
            .OrderByDescending(userBook => userBook.UpdatedAt)
            .Select(userBook => new LibraryBookResponse(
                userBook.Id,
                userBook.BookId,
                userBook.Book.Title,
                userBook.Book.Author,
                userBook.Book.CoverUrl,
                userBook.Status.ToString(),
                userBook.CurrentPage,
                userBook.TotalPages,
                userBook.UpdatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<AddBookToLibraryResponse> AddToLibraryAsync(
        Guid userId,
        string? username,
        string? email,
        AddBookToLibraryRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var user = await db.Users.SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (user is null)
        {
            user = new User
            {
                Id = userId,
                Username = username ?? userId.ToString("D"),
                Email = email
            };
            db.Users.Add(user);
        }
        else
        {
            if (username is not null)
            {
                user.Username = username;
            }

            if (email is not null)
            {
                user.Email = email;
            }
        }

        var googleBooksId = request.GoogleBooksId.Trim();
        var existingUserBook = await db.UserBooks
            .Include(userBook => userBook.Book)
            .SingleOrDefaultAsync(
                userBook => userBook.UserId == userId && userBook.Book.GoogleBooksId == googleBooksId,
                cancellationToken);

        if (existingUserBook is not null)
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new AddBookToLibraryResponse(existingUserBook.Id, existingUserBook.BookId, true);
        }

        var book = await db.Books.SingleOrDefaultAsync(
            candidate => candidate.GoogleBooksId == googleBooksId,
            cancellationToken);
        if (book is null)
        {
            book = new Book
            {
                GoogleBooksId = googleBooksId,
                Isbn = request.Isbn,
                Title = request.Title.Trim(),
                Author = request.Author.Trim(),
                Publisher = request.Publisher?.Trim(),
                PublicationYear = request.PublicationYear,
                CoverUrl = request.CoverUrl
            };
            db.Books.Add(book);
        }

        var userBook = new UserBook
        {
            UserId = userId,
            Book = book
        };
        db.UserBooks.Add(userBook);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new AddBookToLibraryResponse(userBook.Id, book.Id, false);
    }
}
