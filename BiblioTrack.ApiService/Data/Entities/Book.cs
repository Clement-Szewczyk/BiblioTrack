namespace BiblioTrack.ApiService.Data.Entities;

public sealed class Book
{
    public int Id { get; set; }
    public string? BnfArkId { get; set; }
    public string? GoogleBooksId { get; set; }
    public string? Isbn { get; set; }
    public required string Title { get; set; }
    public required string Author { get; set; }
    public string? Publisher { get; set; }
    public int? PublicationYear { get; set; }
    public string? CoverUrl { get; set; }
    public DateTimeOffset ImportedAt { get; set; } = DateTimeOffset.UtcNow;
    public ICollection<UserBook> UserBooks { get; } = new List<UserBook>();
}
