using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using time_banking.Models;
using time_banking.Models.Dtos;
using time_banking.Services;

namespace time_banking.Pages.Admin.Users;

[Authorize(Roles = "Admin")]
public class DetailModel : PageModel
{
    private readonly IUserService _userService;
    private readonly ITransactionService _transactionService;

    public DetailModel(IUserService userService, ITransactionService transactionService)
    {
        _userService = userService;
        _transactionService = transactionService;
    }

    public UserProfileDto? Profile { get; private set; }
    public IReadOnlyList<TransactionHistory> Transactions { get; private set; } = [];
    public int TotalTransactions { get; private set; }

    [BindProperty(SupportsGet = true)]
    public string UserId { get; set; } = string.Empty;

    [BindProperty(SupportsGet = true)]
    public int CurrentPage { get; set; } = 1;

    public async Task<IActionResult> OnGetAsync([FromQuery(Name = "page")] int page = 1, CancellationToken cancellationToken = default)
    {
        CurrentPage = page < 1 ? 1 : page;
        if (string.IsNullOrWhiteSpace(UserId))
        {
            return BadRequest();
        }

        Profile = await _userService.GetUserProfile(UserId, cancellationToken);

        const int pageSize = 5;
        var pageClamped = CurrentPage < 1 ? 1 : CurrentPage;

        var result = await _transactionService.GetFilteredTransactions(new TransactionSearchFilter
        {
            UserId = UserId,
            Page = pageClamped,
            PageSize = pageSize
        }, cancellationToken);

        Transactions = result.Items;
        TotalTransactions = result.TotalCount;
        CurrentPage = pageClamped;

        var queryParams = new List<string>();
        if (!string.IsNullOrWhiteSpace(UserId)) queryParams.Add($"userId={Uri.EscapeDataString(UserId)}");

        var computedTotalPages = time_banking.Helpers.PaginationHelper.ComputeTotalPages(TotalTransactions, pageSize);
        ViewData["BaseUrl"] = "/Admin/Users/Detail" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");
        ViewData["CurrentPage"] = CurrentPage;
        ViewData["TotalPages"] = computedTotalPages;

        return Page();
    }
}
