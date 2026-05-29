using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Models;
using time_banking.Models.Dtos;
using time_banking.Services;

namespace time_banking.Pages;

public class IndexModel : PageModel
{
    private readonly UserManager<AppUser> _userManager;
    private readonly AppDbContext _dbContext;
    private readonly IUserService _userService;

    public IndexModel(UserManager<AppUser> userManager, AppDbContext dbContext, IUserService userService)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _userService = userService;
    }

    public bool IsAuthenticated => User.Identity?.IsAuthenticated == true;
    public UserProfileDto? Profile { get; private set; }
    public UserDashboardStatsDto? Stats { get; private set; }
    public IReadOnlyList<TransactionHistory> RecentActivity { get; private set; } = [];
    public int TasksCreatedTotal { get; private set; }
    public int TasksHelpedTotal { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!IsAuthenticated)
        {
            return RedirectToPage("/Landing");
        }

        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return RedirectToPage("/Landing");
        }

        Profile = await _userService.GetUserProfile(user.Id);
        Stats = await _userService.GetUserDashboardStats(user.Id);

        TasksCreatedTotal = Stats.OpenRequestsCreated + Stats.InProgressRequestsCreated + Stats.CompletedRequestsCreated;
        TasksHelpedTotal = Stats.TasksHelpedTotal;

        RecentActivity = await _dbContext.TransactionHistories
            .AsNoTracking()
            .Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.CreatedAt)
            .Take(6)
            .ToListAsync();

        return Page();
    }
}
