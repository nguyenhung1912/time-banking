using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Models.Dtos;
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

        var createdCountsByStatus = await _dbContext.ServiceRequests
            .AsNoTracking()
            .Where(x =>
                x.CreatorId == userId &&
                (x.Status == RequestStatus.Open ||
                 x.Status == RequestStatus.InProgress ||
                 x.Status == RequestStatus.Completed))
            .GroupBy(x => x.Status)
            .Select(x => new
            {
                Status = x.Key,
                Count = x.Count()
            })
            .ToListAsync(cancellationToken);

        var openCreated = createdCountsByStatus
            .Where(x => x.Status == RequestStatus.Open)
            .Select(x => x.Count)
            .FirstOrDefault();
        var inProgressCreated = createdCountsByStatus
            .Where(x => x.Status == RequestStatus.InProgress)
            .Select(x => x.Count)
            .FirstOrDefault();
        var completedCreated = createdCountsByStatus
            .Where(x => x.Status == RequestStatus.Completed)
            .Select(x => x.Count)
            .FirstOrDefault();

        var tasksHelpedTotal = await _dbContext.ServiceRequests.CountAsync(
            x => x.HelperId == userId,
            cancellationToken);

        return new UserDashboardStatsDto
        {
            OpenRequestsCreated = openCreated,
            InProgressRequestsCreated = inProgressCreated,
            CompletedRequestsCreated = completedCreated,
            TasksHelpedTotal = tasksHelpedTotal
        };
    }

    public async Task UpdateProfile(string userId, UpdateProfileDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        var user = await _dbContext.Users
            .AsTracking()
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new InvalidOperationException("User not found.");

        user.FirstName = dto.FirstName.Trim();
        user.LastName = dto.LastName?.Trim() ?? string.Empty;
        user.PhoneNumber = string.IsNullOrWhiteSpace(dto.PhoneNumber) ? null : dto.PhoneNumber.Trim();
        user.Address = string.IsNullOrWhiteSpace(dto.Address) ? null : dto.Address.Trim();

        if (dto.AvatarUrl is not null)
        {
            user.AvatarUrl = dto.AvatarUrl;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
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
            var keyword = filter.Keyword.Trim().ToLower();
            query = query.Where(x =>
                x.FirstName.ToLower().Contains(keyword) ||
                x.LastName.ToLower().Contains(keyword) ||
                (x.FirstName + " " + x.LastName).ToLower().Contains(keyword) ||
                (x.Email != null && x.Email.ToLower().Contains(keyword)) ||
                (x.UserName != null && x.UserName.ToLower().Contains(keyword)));
        }

        if (filter.IsBanned.HasValue)
        {
            query = query.Where(x => x.IsBanned == filter.IsBanned.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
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
