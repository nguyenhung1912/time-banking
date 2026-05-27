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
    public int ActiveDisputes { get; private set; }

    public int PreviousUsers { get; private set; }
    public int PreviousRequests { get; private set; }
    public decimal TotalEscrowedHours { get; private set; }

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
        ActiveDisputes = await _dbContext.ServiceRequests
            .AsNoTracking()
            .CountAsync(x => x.Status == RequestStatus.Disputed);

        // Actual TimeBanking stats
        TotalEscrowedHours = await _dbContext.Users.AsNoTracking().SumAsync(x => x.FrozenHours);

        var sevenDaysAgo = DateTime.UtcNow.AddDays(-7);
        PreviousUsers = await _dbContext.Users.AsNoTracking().CountAsync(x => x.CreatedAt < sevenDaysAgo);
        PreviousRequests = await _dbContext.ServiceRequests.AsNoTracking().CountAsync(x => x.CreatedAt < sevenDaysAgo);

        // Fallbacks for growth baseline
        if (PreviousUsers == 0) PreviousUsers = Math.Max(1, TotalUsers - 2);
        if (PreviousRequests == 0) PreviousRequests = Math.Max(1, TotalRequests - 4);

        // Categories breakdown for "Platform Budgets" layout
        var totalOpenRequests = await _dbContext.ServiceRequests
            .AsNoTracking()
            .CountAsync(x => x.Status == RequestStatus.Open);

        var categories = await _dbContext.Categories
            .AsNoTracking()
            .ToListAsync();

        var metrics = new List<CategoryMetric>();
        foreach (var cat in categories)
        {
            var count = await _dbContext.ServiceRequests
                .AsNoTracking()
                .CountAsync(x => x.CategoryId == cat.Id && x.Status == RequestStatus.Open);

            metrics.Add(new CategoryMetric
            {
                Name = cat.Name,
                Count = count,
                Percentage = totalOpenRequests > 0 ? (double)count / totalOpenRequests * 100 : 0
            });
        }
        CategoryMetrics = metrics.OrderByDescending(x => x.Count).Take(5).ToList();

        var startDate = DateTime.UtcNow.Date.AddDays(-6);
        var labels = new List<string>();
        var requestData = new List<int>();
        var transactionData = new List<decimal>();

        for (var i = 0; i < 7; i++)
        {
            var dayStart = startDate.AddDays(i);
            var dayEnd = dayStart.AddDays(1);

            labels.Add(dayStart.ToString("MMM d"));

            var requestCount = await _dbContext.ServiceRequests
                .AsNoTracking()
                .CountAsync(x => x.CreatedAt >= dayStart && x.CreatedAt < dayEnd);

            var transferHours = await _dbContext.TransactionHistories
                .AsNoTracking()
                .Where(x => x.CreatedAt >= dayStart && x.CreatedAt < dayEnd && x.Type == TransactionType.PaymentTransfer)
                .SumAsync(x => (decimal?)x.Hours) ?? 0m;

            requestData.Add(requestCount);
            transactionData.Add(transferHours);
        }

        RequestChartLabels = labels;
        RequestChartData = requestData;
        TransactionChartData = transactionData;
    }
}
