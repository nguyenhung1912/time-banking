using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using time_banking.Models.Dtos;
using time_banking.Services;
using time_banking.Helpers;

namespace time_banking.Pages.Admin.Users;

[Authorize(Roles = "Admin")]
public class IndexModel : PageModel
{
    private readonly IUserService _userService;
    private readonly ITransactionService _transactionService;

    public IndexModel(IUserService userService, ITransactionService transactionService)
    {
        _userService = userService;
        _transactionService = transactionService;
    }

    public UserSearchResult? Result { get; private set; }

    [BindProperty(SupportsGet = true)]
    public string? Keyword { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool? IsBanned { get; set; }

    [BindProperty(SupportsGet = true)]
    public int CurrentPage { get; set; } = 1;

    [BindProperty]
    public BalanceAdjustmentInput Adjustment { get; set; } = new();

    public async Task OnGetAsync([FromQuery(Name = "page")] int page = 1, CancellationToken cancellationToken = default)
    {
        await LoadAsync(page, cancellationToken);
    }

    public async Task<IActionResult> OnPostBanAsync(string userId, CancellationToken cancellationToken)
    {
        await _userService.BanUser(userId, cancellationToken);
        return RedirectToPage("/Admin/Users/Index", new { Keyword, IsBanned, page = CurrentPage });
    }

    public async Task<IActionResult> OnPostUnbanAsync(string userId, CancellationToken cancellationToken)
    {
        await _userService.UnbanUser(userId, cancellationToken);
        return RedirectToPage("/Admin/Users/Index", new { Keyword, IsBanned, page = CurrentPage });
    }

    public async Task<IActionResult> OnPostAdjustBalanceAsync(CancellationToken cancellationToken)
    {
        if (Adjustment.HoursDelta == 0)
        {
            ModelState.AddModelError("Adjustment.HoursDelta", "Số giờ điều chỉnh không được bằng không.");
        }

        if (!ModelState.IsValid)
        {
            await LoadAsync(CurrentPage, cancellationToken);
            return Page();
        }

        await _transactionService.AdjustBalance(
            Adjustment.UserId,
            Adjustment.HoursDelta,
            $"Admin điều chỉnh: {Adjustment.Reason.Trim()}",
            cancellationToken);

        return RedirectToPage("/Admin/Users/Index", new { Keyword, IsBanned, page = CurrentPage });
    }

    private async Task LoadAsync(int page = 1, CancellationToken cancellationToken = default)
    {
        CurrentPage = page < 1 ? 1 : page;
        Result = await _userService.GetAllUsers(
            new UserSearchFilter
            {
                Keyword = Keyword,
                IsBanned = IsBanned,
                Page = CurrentPage,
                PageSize = 5
            },
            cancellationToken);

        var queryParams = new List<string>();
        if (!string.IsNullOrWhiteSpace(Keyword)) queryParams.Add($"keyword={Uri.EscapeDataString(Keyword)}");
        if (IsBanned.HasValue) queryParams.Add($"isBanned={IsBanned.Value}");

        ViewData["BaseUrl"] = "/Admin/Users/Index" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");
        ViewData["CurrentPage"] = CurrentPage;
        ViewData["TotalPages"] = PaginationHelper.ComputeTotalPages(Result.TotalCount, Result.PageSize);
    }

    public sealed class BalanceAdjustmentInput
    {
        [Required]
        public string UserId { get; set; } = string.Empty;

        [Range(-1000, 1000)]
        public decimal HoursDelta { get; set; }

        [Required]
        [MaxLength(250)]
        public string Reason { get; set; } = string.Empty;
    }
}
