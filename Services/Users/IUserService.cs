using time_banking.Models;
using time_banking.Models.Dtos;

namespace time_banking.Services;

public interface IUserService
{
    Task<UserProfileDto> GetUserProfile(string userId, CancellationToken cancellationToken = default);
    Task<UserDashboardStatsDto> GetUserDashboardStats(string userId, CancellationToken cancellationToken = default);
    Task UpdateProfile(string userId, UpdateProfileDto dto, CancellationToken cancellationToken = default);
    Task BanUser(string userId, CancellationToken cancellationToken = default);
    Task UnbanUser(string userId, CancellationToken cancellationToken = default);
    Task<UserSearchResult> GetAllUsers(UserSearchFilter filter, CancellationToken cancellationToken = default);
}

public sealed class UpdateProfileDto
{
    public required string FirstName { get; init; }
    public string? LastName { get; init; }
    public string? PhoneNumber { get; init; }
    public string? Address { get; init; }
    public string? AvatarUrl { get; init; }
}
