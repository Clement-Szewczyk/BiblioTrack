using BiblioTrack.Contracts;

namespace BiblioTrack.ApiService.Services;

public interface IBookImportService
{
    Task<ImportLibraryCsvResponse> ImportCsvAsync(
        Guid userId,
        string? username,
        string? email,
        Stream csvStream,
        CancellationToken cancellationToken);
}
