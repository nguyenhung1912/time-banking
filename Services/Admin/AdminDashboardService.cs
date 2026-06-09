using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Models.Enums;
using time_banking.Models.Dtos;

namespace time_banking.Services;

public sealed class AdminDashboardService : IAdminDashboardService
{
    private readonly AppDbContext _dbContext;

    public AdminDashboardService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync(CancellationToken cancellationToken = default)
    {
        var totalUsers = await _dbContext.Users.AsNoTracking().CountAsync(cancellationToken);
        var totalRequests = await _dbContext.ServiceRequests.AsNoTracking().CountAsync(cancellationToken);
        var activeTasks = await _dbContext.ServiceRequests.AsNoTracking()
            .CountAsync(x => x.Status == RequestStatus.InProgress, cancellationToken);
        var openRequests = await _dbContext.ServiceRequests.AsNoTracking()
            .CountAsync(x => x.Status == RequestStatus.Open, cancellationToken);
        var completedRequests = await _dbContext.ServiceRequests.AsNoTracking()
            .CountAsync(x => x.Status == RequestStatus.Completed, cancellationToken);
        var canceledRequests = await _dbContext.ServiceRequests.AsNoTracking()
            .CountAsync(x => x.Status == RequestStatus.Canceled, cancellationToken);
        var totalEscrowedHours = await _dbContext.Users.AsNoTracking()
            .SumAsync(x => x.FrozenHours, cancellationToken);

        var sevenDaysAgo = DateTime.UtcNow.AddDays(-7);
        var previousUsers = await _dbContext.Users.AsNoTracking()
            .CountAsync(x => x.CreatedAt < sevenDaysAgo, cancellationToken);
        var previousRequests = await _dbContext.ServiceRequests.AsNoTracking()
            .CountAsync(x => x.CreatedAt < sevenDaysAgo, cancellationToken);

        var openCountsByCategory = await _dbContext.ServiceRequests
            .AsNoTracking()
            .Where(x => x.Status == RequestStatus.Open)
            .GroupBy(x => x.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var totalOpen = openCountsByCategory.Sum(x => x.Count);
        var countMap = openCountsByCategory.ToDictionary(x => x.CategoryId, x => x.Count);

        var categories = await _dbContext.Categories.AsNoTracking().ToListAsync(cancellationToken);
        var categoryMetrics = categories
            .Select(cat =>
            {
                countMap.TryGetValue(cat.Id, out var count);
                return new CategoryMetricDto
                {
                    Name = cat.Name,
                    Count = count,
                    Percentage = totalOpen > 0 ? (double)count / totalOpen * 100 : 0
                };
            })
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToList();

        var startDate = DateTime.UtcNow.Date.AddDays(-6);
        var endDateExclusive = DateTime.UtcNow.Date.AddDays(1);

        var requestsByDay = await _dbContext.ServiceRequests
            .AsNoTracking()
            .Where(x => x.CreatedAt >= startDate && x.CreatedAt < endDateExclusive)
            .GroupBy(x => x.CreatedAt.Date)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Day, x => x.Count, cancellationToken);

        var transfersByDay = await _dbContext.TransactionHistories
            .AsNoTracking()
            .Where(x =>
                x.CreatedAt >= startDate &&
                x.CreatedAt < endDateExclusive &&
                x.Type == TransactionType.PaymentTransfer)
            .GroupBy(x => x.CreatedAt.Date)
            .Select(g => new { Day = g.Key, Hours = g.Sum(t => t.Hours) / 2m })
            .ToDictionaryAsync(x => x.Day, x => x.Hours, cancellationToken);

        var labels = new List<string>();
        var requestData = new List<int>();
        var transactionData = new List<decimal>();

        for (var i = 0; i < 7; i++)
        {
            var day = startDate.AddDays(i);
            labels.Add(day.ToString("MMM d"));
            requestData.Add(requestsByDay.GetValueOrDefault(day, 0));
            transactionData.Add(transfersByDay.GetValueOrDefault(day, 0m));
        }

        return new DashboardStatsDto
        {
            TotalUsers = totalUsers,
            TotalRequests = totalRequests,
            ActiveTasks = activeTasks,
            OpenRequests = openRequests,
            CompletedRequests = completedRequests,
            CanceledRequests = canceledRequests,
            TotalEscrowedHours = totalEscrowedHours,
            PreviousUsers = previousUsers,
            PreviousRequests = previousRequests,
            CategoryMetrics = categoryMetrics,
            ChartLabels = labels,
            RequestChartData = requestData,
            TransactionChartData = transactionData
        };
    }
}
