namespace BiblioTrack.ApiService.Data.Entities;

public sealed class CollectionBook
{
    public int CollectionId { get; set; }
    public int UserBookId { get; set; }
    public DateTimeOffset AddedAt { get; set; } = DateTimeOffset.UtcNow;
    public Collection Collection { get; set; } = null!;
    public UserBook UserBook { get; set; } = null!;
}
