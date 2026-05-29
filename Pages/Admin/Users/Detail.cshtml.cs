using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Models;
using time_banking.Models.Dtos;
using time_banking.Services;

namespace time_banking.Pages.Admin.Users;

[Authorize(Roles = "Admin")]
public class DetailModel : PageModel
{
    private readonly AppDbContext _dbContext;
    private readonly IUserService _userService;

    public DetailModel(AppDbContext dbContext, IUserService userService)
    {
        _dbContext = dbContext;
        _userService = userService;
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
        var query = _dbContext.TransactionHistories
            .AsNoTracking()
            .Where(x => x.UserId == UserId);

        TotalTransactions = await query.CountAsync(cancellationToken);
        Transactions = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((pageClamped - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        CurrentPage = pageClamped;

        var queryParams = new List<string>();
        if (!string.IsNullOrWhiteSpace(UserId)) queryParams.Add($"userId={Uri.EscapeDataString(UserId)}");

        var computedTotalPages = TotalTransactions == 0 ? 1 : (int)Math.Ceiling((double)TotalTransactions / pageSize);
        ViewData["BaseUrl"] = "/Admin/Users/Detail" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");
        ViewData["CurrentPage"] = CurrentPage;
        ViewData["TotalPages"] = computedTotalPages;

        return Page();
    }
}
