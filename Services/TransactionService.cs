using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Models;
using time_banking.Models.Enums;

namespace time_banking.Services;

public class TransactionService : ITransactionService
{
    private const decimal InitialBonusHours = 10m;
    private readonly AppDbContext _dbContext;

    public TransactionService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task CreateEscrowHold(string userId, int requestId, decimal hours, CancellationToken cancellationToken = default)
    {
        if (hours <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(hours), "Escrow hours must be greater than zero.");
        }

        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var user = await GetUserForUpdate(userId, cancellationToken);
        if (user.AvailableHours < hours)
        {
            throw new InvalidOperationException("Insufficient available hours for escrow hold.");
        }

        var before = user.AvailableHours;
        user.AvailableHours -= hours;
        user.FrozenHours += hours;

        _dbContext.TransactionHistories.Add(new TransactionHistory
        {
            UserId = user.Id,
            RequestId = requestId,
            Type = TransactionType.EscrowHold,
            Hours = hours,
            BalanceBefore = before,
            BalanceAfter = user.AvailableHours,
            Description = $"Escrow hold for request #{requestId}.",
            CreatedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    public async Task RefundEscrow(string userId, int requestId, decimal hours, CancellationToken cancellationToken = default)
    {
        if (hours <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(hours), "Refund hours must be greater than zero.");
        }

        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var user = await GetUserForUpdate(userId, cancellationToken);
        if (user.FrozenHours < hours)
        {
            throw new InvalidOperationException("Insufficient frozen hours to refund.");
        }

        var before = user.AvailableHours;
        user.FrozenHours -= hours;
        user.AvailableHours += hours;

        _dbContext.TransactionHistories.Add(new TransactionHistory
        {
            UserId = user.Id,
            RequestId = requestId,
            Type = TransactionType.EscrowRefund,
            Hours = hours,
            BalanceBefore = before,
            BalanceAfter = user.AvailableHours,
            Description = $"Escrow refund for request #{requestId}.",
            CreatedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    public async Task CompleteTransfer(int requestId, CancellationToken cancellationToken = default)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var request = await _dbContext.ServiceRequests
            .AsTracking()
            .SingleOrDefaultAsync(x => x.Id == requestId, cancellationToken)
            ?? throw new InvalidOperationException($"Request #{requestId} was not found.");

        if (string.IsNullOrWhiteSpace(request.HelperId))
        {
            throw new InvalidOperationException("Cannot complete transfer without an assigned helper.");
        }

        var creator = await GetUserForUpdate(request.CreatorId, cancellationToken);
        var helper = await GetUserForUpdate(request.HelperId, cancellationToken);

        var hours = request.RequiredHours;
        if (creator.FrozenHours < hours)
        {
            throw new InvalidOperationException("Creator does not have sufficient frozen hours for transfer.");
        }

        var creatorBefore = creator.AvailableHours;
        var helperBefore = helper.AvailableHours;

        creator.FrozenHours -= hours;
        helper.AvailableHours += hours;

        _dbContext.TransactionHistories.Add(new TransactionHistory
        {
            UserId = creator.Id,
            RequestId = request.Id,
            Type = TransactionType.PaymentTransfer,
            Hours = hours,
            BalanceBefore = creatorBefore,
            BalanceAfter = creator.AvailableHours,
            Description = $"Payment transfer sent for request #{request.Id}.",
            CreatedAt = DateTime.UtcNow
        });

        _dbContext.TransactionHistories.Add(new TransactionHistory
        {
            UserId = helper.Id,
            RequestId = request.Id,
            Type = TransactionType.PaymentTransfer,
            Hours = hours,
            BalanceBefore = helperBefore,
            BalanceAfter = helper.AvailableHours,
            Description = $"Payment transfer received for request #{request.Id}.",
            CreatedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    public async Task AdjustBalance(string userId, decimal hours, string description, CancellationToken cancellationToken = default)
    {
        if (hours == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(hours), "Balance adjustment cannot be zero.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("Adjustment description is required.", nameof(description));
        }

        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var user = await GetUserForUpdate(userId, cancellationToken);
        var before = user.AvailableHours;
        var after = before + hours;

        if (after < 0)
        {
            throw new InvalidOperationException("Balance adjustment would produce a negative available balance.");
        }

        user.AvailableHours = after;

        _dbContext.TransactionHistories.Add(new TransactionHistory
        {
            UserId = user.Id,
            Type = hours > 0 ? TransactionType.InitialBonus : TransactionType.EscrowRefund,
            Hours = Math.Abs(hours),
            BalanceBefore = before,
            BalanceAfter = after,
            Description = description,
            CreatedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    public async Task GrantInitialBonus(string userId, CancellationToken cancellationToken = default)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        var user = await GetUserForUpdate(userId, cancellationToken);

        var alreadyGranted = await _dbContext.TransactionHistories
            .AsNoTracking()
            .AnyAsync(x => x.UserId == userId && x.Type == TransactionType.InitialBonus, cancellationToken);

        if (alreadyGranted)
        {
            await tx.CommitAsync(cancellationToken);
            return;
        }

        var before = user.AvailableHours;
        user.AvailableHours += InitialBonusHours;

        _dbContext.TransactionHistories.Add(new TransactionHistory
        {
            UserId = user.Id,
            Type = TransactionType.InitialBonus,
            Hours = InitialBonusHours,
            BalanceBefore = before,
            BalanceAfter = user.AvailableHours,
            Description = "Welcome bonus for new account registration.",
            CreatedAt = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
    }

    private async Task<AppUser> GetUserForUpdate(string userId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        return await _dbContext.Users
            .AsTracking()
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new InvalidOperationException($"User '{userId}' was not found.");
    }
}
