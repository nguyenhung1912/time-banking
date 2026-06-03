using System.Text;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using time_banking.Helpers;
using time_banking.Models;
using time_banking.Models.Dtos;
using time_banking.Models.Enums;
using time_banking.Services;

namespace time_banking.Pages.Admin.Transactions;

[Authorize(Roles = "Admin")]
public class IndexModel : PageModel
{
    private readonly ITransactionService _transactionService;
    private const int PageSize = 5;

    public IndexModel(ITransactionService transactionService)
    {
        _transactionService = transactionService;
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
        var result = await _transactionService.GetFilteredTransactions(new TransactionSearchFilter
        {
            UserKeyword = UserKeyword,
            Type = Type,
            DateFrom = DateFrom,
            DateTo = DateTo,
            Page = 1,
            PageSize = 2000
        }, cancellationToken);

        var items = result.Items;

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
        var result = await _transactionService.GetFilteredTransactions(new TransactionSearchFilter
        {
            UserKeyword = UserKeyword,
            Type = Type,
            DateFrom = DateFrom,
            DateTo = DateTo,
            Page = CurrentPage,
            PageSize = PageSize
        }, cancellationToken);

        TotalCount = result.TotalCount;
        TotalPages = PaginationHelper.ComputeTotalPages(TotalCount, PageSize);

        var pageClamped = PaginationHelper.ClampPage(CurrentPage, TotalPages);
        if (pageClamped != CurrentPage)
        {
            result = await _transactionService.GetFilteredTransactions(new TransactionSearchFilter
            {
                UserKeyword = UserKeyword,
                Type = Type,
                DateFrom = DateFrom,
                DateTo = DateTo,
                Page = pageClamped,
                PageSize = PageSize
            }, cancellationToken);
        }

        Transactions = result.Items;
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
}
