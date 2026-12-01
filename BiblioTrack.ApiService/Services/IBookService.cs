using BiblioTrack.Contracts;

namespace BiblioTrack.ApiService.Services;

public interface IBookService
{
    Task<IReadOnlyList<RecentBookResponse>> GetRecentAsync(CancellationToken cancellationToken);
}
