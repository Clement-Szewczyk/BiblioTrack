using BiblioTrack.Contracts;

namespace BiblioTrack.ApiService.Services;

public interface IUserAdminService
{
    Task<IReadOnlyList<AdminUserResponse>> GetUsersAsync(CancellationToken cancellationToken);

    /// <summary>Enables or disables a user; returns null if the user does not exist.</summary>
    Task<AdminUserResponse?> SetActiveAsync(Guid userId, bool isActive, CancellationToken cancellationToken);
}
