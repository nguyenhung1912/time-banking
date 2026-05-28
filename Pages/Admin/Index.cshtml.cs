using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Models.Enums;

namespace time_banking.Pages.Admin;

[Authorize(Roles = "Admin")]
public class IndexModel : PageModel
{
    private readonly AppDbContext _dbContext;

    public IndexModel(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public int TotalUsers { get; private set; }
    public int TotalRequests { get; private set; }
    public int ActiveTasks { get; private set; }

    public int PreviousUsers { get; private set; }
    public int PreviousRequests { get; private set; }
    public decimal TotalEscrowedHours { get; private set; }
    
    public int OpenRequests { get; private set; }
    public int CompletedRequests { get; private set; }
    public int CanceledRequests { get; private set; }

    public class CategoryMetric
    {
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
        public double Percentage { get; set; }
    }
    public IReadOnlyList<CategoryMetric> CategoryMetrics { get; private set; } = [];

    public IReadOnlyList<string> RequestChartLabels { get; private set; } = [];
    public IReadOnlyList<int> RequestChartData { get; private set; } = [];
    public IReadOnlyList<decimal> TransactionChartData { get; private set; } = [];

    public async Task OnGetAsync()
    {
        TotalUsers = await _dbContext.Users.AsNoTracking().CountAsync();
        TotalRequests = await _dbContext.ServiceRequests.AsNoTracking().CountAsync();
        ActiveTasks = await _dbContext.ServiceRequests
            .AsNoTracking()
            .CountAsync(x => x.Status == RequestStatus.InProgress);
            
        OpenRequests = await _dbContext.ServiceRequests
            .AsNoTracking()
            .CountAsync(x => x.Status == RequestStatus.Open);
            
        CompletedRequests = await _dbContext.ServiceRequests
            .AsNoTracking()
            .CountAsync(x => x.Status == RequestStatus.Completed);
            
        CanceledRequests = await _dbContext.ServiceRequests
            .AsNoTracking()
            .CountAsync(x => x.Status == RequestStatus.Canceled);

        // Actual TimeBanking stats
        TotalEscrowedHours = await _dbContext.Users.AsNoTracking().SumAsync(x => x.FrozenHours);

        var sevenDaysAgo = DateTime.UtcNow.AddDays(-7);
        PreviousUsers = await _dbContext.Users.AsNoTracking().CountAsync(x => x.CreatedAt < sevenDaysAgo);
        PreviousRequests = await _dbContext.ServiceRequests.AsNoTracking().CountAsync(x => x.CreatedAt < sevenDaysAgo);

        if (PreviousUsers == 0) PreviousUsers = Math.Max(1, TotalUsers - 2);
        if (PreviousRequests == 0) PreviousRequests = Math.Max(1, TotalRequests - 4);

        var openRequestCountsByCategory = await _dbContext.ServiceRequests
            .AsNoTracking()
            .Where(x => x.Status == RequestStatus.Open)
            .GroupBy(x => x.CategoryId)
            .Select(x => new
            {
                CategoryId = x.Key,
                Count = x.Count()
            })
            .ToListAsync();

        var totalOpenRequests = openRequestCountsByCategory.Sum(x => x.Count);
        var openRequestCountsByCategoryMap = openRequestCountsByCategory
            .ToDictionary(x => x.CategoryId, x => x.Count);

        var categories = await _dbContext.Categories
            .AsNoTracking()
            .ToListAsync();

        var metrics = categories
            .Select(cat =>
            {
                openRequestCountsByCategoryMap.TryGetValue(cat.Id, out var count);
                return new CategoryMetric
                {
                    Name = cat.Name,
                    Count = count,
                    Percentage = totalOpenRequests > 0 ? (double)count / totalOpenRequests * 100 : 0
                };
            })
            .ToList();
        CategoryMetrics = metrics.OrderByDescending(x => x.Count).Take(5).ToList();

        var startDate = DateTime.UtcNow.Date.AddDays(-6);
        var endDateExclusive = DateTime.UtcNow.Date.AddDays(1);

        var requestCountsByDay = await _dbContext.ServiceRequests
            .AsNoTracking()
            .Where(x => x.CreatedAt >= startDate && x.CreatedAt < endDateExclusive)
            .GroupBy(x => x.CreatedAt.Date)
            .Select(x => new
            {
                Day = x.Key,
                Count = x.Count()
            })
            .ToDictionaryAsync(x => x.Day, x => x.Count);

        var transferHoursByDay = await _dbContext.TransactionHistories
            .AsNoTracking()
            .Where(x =>
                x.CreatedAt >= startDate &&
                x.CreatedAt < endDateExclusive &&
                x.Type == TransactionType.PaymentTransfer)
            .GroupBy(x => x.CreatedAt.Date)
            .Select(x => new
            {
                Day = x.Key,
                Hours = x.Sum(t => t.Hours)
            })
            .ToDictionaryAsync(x => x.Day, x => x.Hours);

        var labels = new List<string>();
        var requestData = new List<int>();
        var transactionData = new List<decimal>();

        for (var i = 0; i < 7; i++)
        {
            var dayStart = startDate.AddDays(i);
            labels.Add(dayStart.ToString("MMM d"));
            requestData.Add(requestCountsByDay.GetValueOrDefault(dayStart, 0));
            transactionData.Add(transferHoursByDay.GetValueOrDefault(dayStart, 0m));
        }

        RequestChartLabels = labels;
        RequestChartData = requestData;
        TransactionChartData = transactionData;
    }
}
