using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Models.Enums;

namespace time_banking.Services;

public class UserService : IUserService
{
    private readonly AppDbContext _dbContext;
    private readonly IRatingService _ratingService;

    public UserService(AppDbContext dbContext, IRatingService ratingService)
    {
        _dbContext = dbContext;
        _ratingService = ratingService;
    }

    public async Task<UserProfileDto> GetUserProfile(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        var user = await _dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new InvalidOperationException("User not found.");

        var averageRating = await _ratingService.GetAverageRating(userId, cancellationToken);

        return new UserProfileDto
        {
            User = user,
            AverageRating = averageRating
        };
    }

    public async Task<UserDashboardStatsDto> GetUserDashboardStats(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        var openCreated = await _dbContext.ServiceRequests.CountAsync(
            x => x.CreatorId == userId && x.Status == RequestStatus.Open,
            cancellationToken);

        var inProgressCreated = await _dbContext.ServiceRequests.CountAsync(
            x => x.CreatorId == userId && x.Status == RequestStatus.InProgress,
            cancellationToken);

        var completedCreated = await _dbContext.ServiceRequests.CountAsync(
            x => x.CreatorId == userId && x.Status == RequestStatus.Completed,
            cancellationToken);

        var openAccepted = await _dbContext.ServiceRequests.CountAsync(
            x => x.HelperId == userId && x.Status == RequestStatus.Open,
            cancellationToken);

        var inProgressAccepted = await _dbContext.ServiceRequests.CountAsync(
            x => x.HelperId == userId && x.Status == RequestStatus.InProgress,
            cancellationToken);

        var completedAccepted = await _dbContext.ServiceRequests.CountAsync(
            x => x.HelperId == userId && x.Status == RequestStatus.Completed,
            cancellationToken);

        return new UserDashboardStatsDto
        {
            OpenRequestsCreated = openCreated,
            InProgressRequestsCreated = inProgressCreated,
            CompletedRequestsCreated = completedCreated,
            OpenTasksAccepted = openAccepted,
            InProgressTasksAccepted = inProgressAccepted,
            CompletedTasksAccepted = completedAccepted
        };
    }

    public async Task BanUser(string userId, CancellationToken cancellationToken = default)
    {
        await SetBanState(userId, true, cancellationToken);
    }

    public async Task UnbanUser(string userId, CancellationToken cancellationToken = default)
    {
        await SetBanState(userId, false, cancellationToken);
    }

    public async Task<UserSearchResult> GetAllUsers(UserSearchFilter filter, CancellationToken cancellationToken = default)
    {
        var page = filter.Page < 1 ? 1 : filter.Page;
        var pageSize = filter.PageSize < 1 ? 20 : Math.Min(filter.PageSize, 100);

        var query = _dbContext.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var keyword = filter.Keyword.Trim();
            query = query.Where(x =>
                x.FirstName.Contains(keyword) ||
                x.LastName.Contains(keyword) ||
                (x.Email != null && x.Email.Contains(keyword)) ||
                (x.UserName != null && x.UserName.Contains(keyword)));
        }

        if (filter.IsBanned.HasValue)
        {
            query = query.Where(x => x.IsBanned == filter.IsBanned.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(x => x.FirstName)
            .ThenBy(x => x.LastName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new UserSearchResult
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    private async Task SetBanState(string userId, bool isBanned, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        var user = await _dbContext.Users
            .AsTracking()
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new InvalidOperationException("User not found.");

        user.IsBanned = isBanned;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
