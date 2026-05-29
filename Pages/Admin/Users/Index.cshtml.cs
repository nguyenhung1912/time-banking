using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using time_banking.Models.Dtos;
using time_banking.Services;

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
    public int PageNumber { get; set; } = 1;

    [BindProperty]
    public BalanceAdjustmentInput Adjustment { get; set; } = new();

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostBanAsync(string userId, CancellationToken cancellationToken)
    {
        await _userService.BanUser(userId, cancellationToken);
        return RedirectToPage(new { Keyword, IsBanned, PageNumber });
    }

    public async Task<IActionResult> OnPostUnbanAsync(string userId, CancellationToken cancellationToken)
    {
        await _userService.UnbanUser(userId, cancellationToken);
        return RedirectToPage(new { Keyword, IsBanned, PageNumber });
    }

    public async Task<IActionResult> OnPostAdjustBalanceAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await LoadAsync(cancellationToken);
            return Page();
        }

        await _transactionService.AdjustBalance(
            Adjustment.UserId,
            Adjustment.HoursDelta,
            $"Admin điều chỉnh: {Adjustment.Reason.Trim()}",
            cancellationToken);

        return RedirectToPage(new { Keyword, IsBanned, PageNumber });
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Result = await _userService.GetAllUsers(
            new UserSearchFilter
            {
                Keyword = Keyword,
                IsBanned = IsBanned,
                Page = PageNumber,
                PageSize = 5
            },
            cancellationToken);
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
