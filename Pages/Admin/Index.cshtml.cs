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
