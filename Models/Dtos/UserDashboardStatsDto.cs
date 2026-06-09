namespace time_banking.Models.Dtos;

public sealed class UserDashboardStatsDto
{
    public required int OpenRequestsCreated { get; init; }
    public required int InProgressRequestsCreated { get; init; }
    public required int CompletedRequestsCreated { get; init; }
    public required int TasksHelpedTotal { get; init; }
}
