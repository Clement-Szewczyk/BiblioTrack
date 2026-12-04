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
                userBook.Book.GoogleBooksId,
                userBook.Book.Title,
                userBook.Book.Author,
                userBook.Book.CoverUrl,
                userBook.Status.ToString(),
                userBook.CurrentPage,
                userBook.TotalPages,
                userBook.Rating,
                userBook.Review,
                userBook.UpdatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<LibraryBookResponse?> UpdateLibraryBookAsync(
        Guid userId,
        int userBookId,
        UpdateLibraryBookRequest request,
        CancellationToken cancellationToken)
    {
        var userBook = await db.UserBooks
            .Include(candidate => candidate.Book)
            .SingleOrDefaultAsync(
                candidate => candidate.Id == userBookId && candidate.UserId == userId,
                cancellationToken);
        if (userBook is null)
        {
            return null;
        }

        userBook.Status = Enum.Parse<ReadingStatus>(request.Status, ignoreCase: false);
        userBook.CurrentPage = request.CurrentPage;
        userBook.TotalPages = request.TotalPages;
        userBook.Rating = request.Rating;
        userBook.Review = request.Review?.Trim();
        userBook.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        return new LibraryBookResponse(
            userBook.Id,
            userBook.BookId,
            userBook.Book.GoogleBooksId,
            userBook.Book.Title,
            userBook.Book.Author,
            userBook.Book.CoverUrl,
            userBook.Status.ToString(),
            userBook.CurrentPage,
            userBook.TotalPages,
            userBook.Rating,
            userBook.Review,
            userBook.UpdatedAt);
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
            if (existingUserBook.TotalPages == 0 && request.PageCount is > 0)
            {
                existingUserBook.TotalPages = request.PageCount.Value;
                existingUserBook.UpdatedAt = DateTimeOffset.UtcNow;
            }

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
            Book = book,
            TotalPages = request.PageCount ?? 0
        };
        db.UserBooks.Add(userBook);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new AddBookToLibraryResponse(userBook.Id, book.Id, false);
    }
}
