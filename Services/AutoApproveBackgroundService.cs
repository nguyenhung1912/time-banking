using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Models.Enums;

namespace time_banking.Services;

public class AutoApproveBackgroundService : BackgroundService
{
    private static readonly TimeSpan ScanInterval = TimeSpan.FromHours(1);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AutoApproveBackgroundService> _logger;

    public AutoApproveBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<AutoApproveBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Auto-approve background service started.");

        await ProcessAutoApprovals(stoppingToken);

        using var timer = new PeriodicTimer(ScanInterval);
        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            await ProcessAutoApprovals(stoppingToken);
        }
    }

    private async Task ProcessAutoApprovals(CancellationToken cancellationToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var transactionService = scope.ServiceProvider.GetRequiredService<ITransactionService>();

            var cutoff = DateTime.UtcNow.AddDays(-7);

            var requestIds = await dbContext.ServiceRequests
                .AsNoTracking()
                .Where(x => x.Status == RequestStatus.InProgress)
                .Where(x => x.CompletionReportedAt.HasValue && x.CompletionReportedAt.Value <= cutoff)
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);

            if (requestIds.Count == 0)
            {
                _logger.LogDebug("Auto-approve scan complete. No eligible requests found.");
                return;
            }

            _logger.LogInformation("Auto-approve scan found {Count} eligible request(s).", requestIds.Count);

            foreach (var requestId in requestIds)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    var request = await dbContext.ServiceRequests
                        .AsTracking()
                        .SingleOrDefaultAsync(x => x.Id == requestId, cancellationToken);

                    if (request is null)
                    {
                        continue;
                    }

                    if (request.Status != RequestStatus.InProgress || !request.CompletionReportedAt.HasValue || request.CompletionReportedAt.Value > cutoff)
                    {
                        continue;
                    }

                    await transactionService.CompleteTransfer(request.Id, cancellationToken);

                    request.Status = RequestStatus.Completed;
                    request.CompletedAt = DateTime.UtcNow;
                    await dbContext.SaveChangesAsync(cancellationToken);

                    _logger.LogInformation("Auto-approved request #{RequestId} after 7-day timeout.", request.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed auto-approving request #{RequestId}.", requestId);
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Auto-approve scan failed.");
        }
    }
}
