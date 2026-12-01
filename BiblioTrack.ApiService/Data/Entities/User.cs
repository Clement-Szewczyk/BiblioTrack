namespace BiblioTrack.ApiService.Data.Entities;

public sealed class User
{
    public Guid Id { get; set; }
    public required string Username { get; set; }
    public required string Email { get; set; }
    public string Role { get; set; } = "User";
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public ICollection<UserBook> UserBooks { get; } = new List<UserBook>();
    public ICollection<Collection> Collections { get; } = new List<Collection>();
}
