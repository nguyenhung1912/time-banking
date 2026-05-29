namespace time_banking.Services;

public interface IAdminDashboardService
{
    Task<DashboardStatsDto> GetDashboardStatsAsync(CancellationToken cancellationToken = default);
}

public sealed class DashboardStatsDto
{
    public int TotalUsers { get; init; }
    public int TotalRequests { get; init; }
    public int ActiveTasks { get; init; }
    public int PreviousUsers { get; init; }
    public int PreviousRequests { get; init; }
    public decimal TotalEscrowedHours { get; init; }

    public int OpenRequests { get; init; }
    public int CompletedRequests { get; init; }
    public int CanceledRequests { get; init; }

    public IReadOnlyList<CategoryMetricDto> CategoryMetrics { get; init; } = [];

    public IReadOnlyList<string> ChartLabels { get; init; } = [];
    public IReadOnlyList<int> RequestChartData { get; init; } = [];
    public IReadOnlyList<decimal> TransactionChartData { get; init; } = [];
}

public sealed class CategoryMetricDto
{
    public string Name { get; init; } = string.Empty;
    public int Count { get; init; }
    public double Percentage { get; init; }
}
