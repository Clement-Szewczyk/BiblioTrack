using BiblioTrack.ApiService.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace BiblioTrack.ApiService.Data;

public sealed class BiblioTrackDbContext(DbContextOptions<BiblioTrackDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<UserBook> UserBooks => Set<UserBook>();
    public DbSet<Collection> Collections => Set<Collection>();
    public DbSet<CollectionBook> CollectionBooks => Set<CollectionBook>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Username).HasMaxLength(100).IsRequired();
            entity.Property(user => user.Email).HasMaxLength(320);
            entity.Property(user => user.Role).HasMaxLength(20).IsRequired();
        });

        modelBuilder.Entity<Book>(entity =>
        {
            entity.HasKey(book => book.Id);
            entity.HasIndex(book => book.BnfArkId).IsUnique();
            entity.HasIndex(book => book.GoogleBooksId).IsUnique();
            entity.Property(book => book.BnfArkId).HasMaxLength(100);
            entity.Property(book => book.GoogleBooksId).HasMaxLength(100);
            entity.Property(book => book.Isbn).HasMaxLength(20);
            entity.Property(book => book.Title).HasMaxLength(500).IsRequired();
            entity.Property(book => book.Author).HasMaxLength(500).IsRequired();
            entity.Property(book => book.Publisher).HasMaxLength(300);
            entity.Property(book => book.CoverUrl).HasMaxLength(2000);
        });

        modelBuilder.Entity<UserBook>(entity =>
        {
            entity.HasKey(userBook => userBook.Id);
            entity.HasIndex(userBook => new { userBook.UserId, userBook.BookId }).IsUnique();
            entity.Property(userBook => userBook.Status).HasConversion<string>().HasMaxLength(20);
            entity.Property(userBook => userBook.Review).HasMaxLength(4000);
            entity.HasOne(userBook => userBook.User)
                .WithMany(user => user.UserBooks)
                .HasForeignKey(userBook => userBook.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(userBook => userBook.Book)
                .WithMany(book => book.UserBooks)
                .HasForeignKey(userBook => userBook.BookId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Collection>(entity =>
        {
            entity.HasKey(collection => collection.Id);
            entity.Property(collection => collection.Name).HasMaxLength(100).IsRequired();
            entity.Property(collection => collection.Description).HasMaxLength(1000);
            entity.HasOne(collection => collection.User)
                .WithMany(user => user.Collections)
                .HasForeignKey(collection => collection.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CollectionBook>(entity =>
        {
            entity.HasKey(collectionBook => new { collectionBook.CollectionId, collectionBook.UserBookId });
            entity.HasOne(collectionBook => collectionBook.Collection)
                .WithMany(collection => collection.CollectionBooks)
                .HasForeignKey(collectionBook => collectionBook.CollectionId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(collectionBook => collectionBook.UserBook)
                .WithMany(userBook => userBook.CollectionBooks)
                .HasForeignKey(collectionBook => collectionBook.UserBookId)
                .OnDelete(DeleteBehavior.NoAction);
        });
    }
}
