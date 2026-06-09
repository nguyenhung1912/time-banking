using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using time_banking.Services;
using time_banking.Models.Dtos;

namespace time_banking.Pages.Admin;

[Authorize(Roles = "Admin")]
public class IndexModel : PageModel
{
    private readonly IAdminDashboardService _dashboardService;

    public IndexModel(IAdminDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    public DashboardStatsDto Stats { get; private set; } = null!;

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Stats = await _dashboardService.GetDashboardStatsAsync(cancellationToken);
    }
}
