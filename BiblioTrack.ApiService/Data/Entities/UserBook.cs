namespace BiblioTrack.ApiService.Data.Entities;

public sealed class UserBook
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public int BookId { get; set; }
    public ReadingStatus Status { get; set; } = ReadingStatus.ToRead;
    public int CurrentPage { get; set; }
    public int TotalPages { get; set; }
    public int? Rating { get; set; }
    public string? Review { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public User User { get; set; } = null!;
    public Book Book { get; set; } = null!;
    public ICollection<CollectionBook> CollectionBooks { get; } = new List<CollectionBook>();
}
