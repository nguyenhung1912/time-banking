using time_banking.Models.Dtos;

namespace time_banking.Services;

public interface IAdminDashboardService
{
    Task<DashboardStatsDto> GetDashboardStatsAsync(CancellationToken cancellationToken = default);
}
