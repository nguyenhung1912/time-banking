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
    public int PageNumber { get; set; } = 1;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(UserId))
        {
            return BadRequest();
        }

        Profile = await _userService.GetUserProfile(UserId, cancellationToken);

        const int pageSize = 5;
        var page = PageNumber < 1 ? 1 : PageNumber;
        var query = _dbContext.TransactionHistories
            .AsNoTracking()
            .Where(x => x.UserId == UserId);

        TotalTransactions = await query.CountAsync(cancellationToken);
        Transactions = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        PageNumber = page;

        return Page();
    }
}
