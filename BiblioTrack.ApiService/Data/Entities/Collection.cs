namespace BiblioTrack.ApiService.Data.Entities;

public sealed class Collection
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public User User { get; set; } = null!;
    public ICollection<CollectionBook> CollectionBooks { get; } = new List<CollectionBook>();
}
