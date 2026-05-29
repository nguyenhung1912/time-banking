using System.Text;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Helpers;
using time_banking.Models;
using time_banking.Models.Enums;

namespace time_banking.Pages.Admin.Transactions;

[Authorize(Roles = "Admin")]
public class IndexModel : PageModel
{
    private readonly AppDbContext _dbContext;
    private const int PageSize = 5;

    public IndexModel(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [BindProperty(SupportsGet = true)]
    public string? UserKeyword { get; set; }

    [BindProperty(SupportsGet = true)]
    public TransactionType? Type { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? DateFrom { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? DateTo { get; set; }

    [BindProperty(SupportsGet = true)]
    public int CurrentPage { get; set; } = 1;

    public IReadOnlyList<TransactionHistory> Transactions { get; private set; } = [];
    public int TotalCount { get; private set; }
    public int TotalPages { get; private set; }

    public async Task OnGetAsync([FromQuery(Name = "page")] int page = 1, CancellationToken cancellationToken = default)
    {
        CurrentPage = page < 1 ? 1 : page;
        await LoadAsync(cancellationToken);
    }

    public async Task<IActionResult> OnGetExportCsvAsync(CancellationToken cancellationToken)
    {
        var query = BuildQuery();
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Take(2000)
            .ToListAsync(cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("Id,CreatedAtUtc,UserId,UserEmail,RequestId,Type,Hours,BalanceBefore,BalanceAfter,Description");

        foreach (var row in items)
        {
            static string Esc(string? text)
            {
                var value = text ?? string.Empty;
                return $"\"{value.Replace("\"", "\"\"")}\"";
            }

            sb.AppendLine(string.Join(",",
                row.Id,
                row.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
                Esc(row.UserId),
                Esc(row.User.Email),
                row.RequestId?.ToString() ?? string.Empty,
                row.Type,
                row.Hours,
                row.BalanceBefore,
                row.BalanceAfter,
                Esc(row.Description)));
        }

        var fileBytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(
            fileBytes,
            "text/csv",
            $"transactions-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv");
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var query = BuildQuery();

        TotalCount = await query.CountAsync(cancellationToken);
        TotalPages = PaginationHelper.ComputeTotalPages(TotalCount, PageSize);

        var pageClamped = PaginationHelper.ClampPage(CurrentPage, TotalPages);

        Transactions = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((pageClamped - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        CurrentPage = pageClamped;

        var queryParams = new List<string>();
        if (!string.IsNullOrWhiteSpace(UserKeyword)) queryParams.Add($"userKeyword={Uri.EscapeDataString(UserKeyword)}");
        if (Type.HasValue) queryParams.Add($"type={Type.Value}");
        if (DateFrom.HasValue) queryParams.Add($"dateFrom={DateFrom.Value:yyyy-MM-dd}");
        if (DateTo.HasValue) queryParams.Add($"dateTo={DateTo.Value:yyyy-MM-dd}");

        ViewData["BaseUrl"] = "/Admin/Transactions/Index" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");
        ViewData["CurrentPage"] = CurrentPage;
        ViewData["TotalPages"] = TotalPages;
    }


    private IQueryable<TransactionHistory> BuildQuery()
    {
        var query = _dbContext.TransactionHistories
            .AsNoTracking()
            .Include(x => x.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(UserKeyword))
        {
            var keyword = UserKeyword.Trim();
            query = query.Where(x =>
                x.UserId.Contains(keyword) ||
                (x.User.Email != null && x.User.Email.Contains(keyword)) ||
                x.User.FirstName.Contains(keyword) ||
                x.User.LastName.Contains(keyword));
        }

        if (Type.HasValue)
        {
            query = query.Where(x => x.Type == Type.Value);
        }

        if (DateFrom.HasValue)
        {
            var from = DateFrom.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(x => x.CreatedAt >= from);
        }

        if (DateTo.HasValue)
        {
            var toExclusive = DateTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(x => x.CreatedAt < toExclusive);
        }

        return query;
    }
}
