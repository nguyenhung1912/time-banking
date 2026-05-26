using time_banking.Models;
using time_banking.Models.Enums;

namespace time_banking.Services;

public interface IUserService
{
    Task<UserProfileDto> GetUserProfile(string userId, CancellationToken cancellationToken = default);
    Task<UserDashboardStatsDto> GetUserDashboardStats(string userId, CancellationToken cancellationToken = default);
    Task BanUser(string userId, CancellationToken cancellationToken = default);
    Task UnbanUser(string userId, CancellationToken cancellationToken = default);
    Task<UserSearchResult> GetAllUsers(UserSearchFilter filter, CancellationToken cancellationToken = default);
}

public sealed class UserProfileDto
{
    public required AppUser User { get; init; }
    public required double AverageRating { get; init; }
}

public sealed class UserDashboardStatsDto
{
    public required int OpenRequestsCreated { get; init; }
    public required int InProgressRequestsCreated { get; init; }
    public required int CompletedRequestsCreated { get; init; }
    public required int OpenTasksAccepted { get; init; }
    public required int InProgressTasksAccepted { get; init; }
    public required int CompletedTasksAccepted { get; init; }
}

public sealed class UserSearchFilter
{
    public string? Keyword { get; init; }
    public bool? IsBanned { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed class UserSearchResult
{
    public required IReadOnlyList<AppUser> Items { get; init; }
    public required int TotalCount { get; init; }
    public required int Page { get; init; }
    public required int PageSize { get; init; }
}
