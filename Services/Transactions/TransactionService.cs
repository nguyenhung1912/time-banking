using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Models;
using time_banking.Models.Dtos;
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
            throw new ArgumentOutOfRangeException(nameof(hours), "Số giờ tạm giữ phải lớn hơn không.");
        }

        var activeTx = _dbContext.Database.CurrentTransaction;
        var tx = activeTx == null ? await _dbContext.Database.BeginTransactionAsync(cancellationToken) : null;
        try
        {
            var user = await GetUserForUpdate(userId, cancellationToken);
            if (user.AvailableHours < hours)
            {
                throw new InvalidOperationException("Không đủ số giờ khả dụng để thực hiện tạm giữ.");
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
                Description = $"Tạm giữ cho yêu cầu #{requestId}.",
                CreatedAt = DateTime.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
            }
        }
        catch
        {
            if (tx != null)
            {
                await tx.RollbackAsync(cancellationToken);
            }
            throw;
        }
    }

    public async Task RefundEscrow(string userId, int requestId, decimal hours, CancellationToken cancellationToken = default)
    {
        if (hours <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(hours), "Số giờ hoàn trả phải lớn hơn không.");
        }

        var activeTx = _dbContext.Database.CurrentTransaction;
        var tx = activeTx == null ? await _dbContext.Database.BeginTransactionAsync(cancellationToken) : null;
        try
        {
            var user = await GetUserForUpdate(userId, cancellationToken);
            if (user.FrozenHours < hours)
            {
                throw new InvalidOperationException("Không đủ số giờ đang đóng băng để hoàn trả.");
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
                Description = $"Hoàn trả từ yêu cầu #{requestId}.",
                CreatedAt = DateTime.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
            }
        }
        catch
        {
            if (tx != null)
            {
                await tx.RollbackAsync(cancellationToken);
            }
            throw;
        }
    }

    public async Task CompleteTransfer(int requestId, CancellationToken cancellationToken = default)
    {
        var activeTx = _dbContext.Database.CurrentTransaction;
        var tx = activeTx == null ? await _dbContext.Database.BeginTransactionAsync(cancellationToken) : null;
        try
        {
            var request = await _dbContext.ServiceRequests
                .AsTracking()
                .SingleOrDefaultAsync(x => x.Id == requestId, cancellationToken)
                ?? throw new InvalidOperationException($"Không tìm thấy yêu cầu #{requestId}.");

            if (string.IsNullOrWhiteSpace(request.HelperId))
            {
                throw new InvalidOperationException("Không thể hoàn tất giao dịch nếu chưa có người hỗ trợ được chỉ định.");
            }

            var creator = await GetUserForUpdate(request.CreatorId, cancellationToken);
            var helper = await GetUserForUpdate(request.HelperId, cancellationToken);

            var hours = request.RequiredHours;
            if (creator.FrozenHours < hours)
            {
                throw new InvalidOperationException("Người tạo không đủ số giờ đóng băng để thực hiện giao dịch.");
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
                Description = $"Chuyển thanh toán cho yêu cầu #{request.Id}.",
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
                Description = $"Nhận thanh toán từ yêu cầu #{request.Id}.",
                CreatedAt = DateTime.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
            }
        }
        catch
        {
            if (tx != null)
            {
                await tx.RollbackAsync(cancellationToken);
            }
            throw;
        }
    }

    public async Task AdjustBalance(string userId, decimal hours, string description, CancellationToken cancellationToken = default)
    {
        if (hours == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(hours), "Số giờ điều chỉnh số dư không được bằng không.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new ArgumentException("Bắt buộc phải có mô tả cho việc điều chỉnh.", nameof(description));
        }

        var activeTx = _dbContext.Database.CurrentTransaction;
        var tx = activeTx == null ? await _dbContext.Database.BeginTransactionAsync(cancellationToken) : null;
        try
        {
            var user = await GetUserForUpdate(userId, cancellationToken);
            var before = user.AvailableHours;
            var after = before + hours;

            if (after < 0)
            {
                throw new InvalidOperationException("Việc điều chỉnh sẽ dẫn đến số dư khả dụng bị âm.");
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
            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
            }
        }
        catch
        {
            if (tx != null)
            {
                await tx.RollbackAsync(cancellationToken);
            }
            throw;
        }
    }

    public async Task GrantInitialBonus(string userId, CancellationToken cancellationToken = default)
    {
        var activeTx = _dbContext.Database.CurrentTransaction;
        var tx = activeTx == null ? await _dbContext.Database.BeginTransactionAsync(cancellationToken) : null;
        try
        {
            var user = await GetUserForUpdate(userId, cancellationToken);

            var alreadyGranted = await _dbContext.TransactionHistories
                .AsNoTracking()
                .AnyAsync(x => x.UserId == userId && x.Type == TransactionType.InitialBonus, cancellationToken);

            if (alreadyGranted)
            {
                if (tx != null)
                {
                    await tx.CommitAsync(cancellationToken);
                }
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
                Description = "Thưởng đăng ký dành cho người dùng mới.",
                CreatedAt = DateTime.UtcNow
            });

            await _dbContext.SaveChangesAsync(cancellationToken);
            if (tx != null)
            {
                await tx.CommitAsync(cancellationToken);
            }
        }
        catch
        {
            if (tx != null)
            {
                await tx.RollbackAsync(cancellationToken);
            }
            throw;
        }
    }

    private async Task<AppUser> GetUserForUpdate(string userId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("Bắt buộc phải cung cấp ID người dùng.", nameof(userId));
        }

        return await _dbContext.Users
            .AsTracking()
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new InvalidOperationException($"Không tìm thấy người dùng '{userId}'.");
    }

    public async Task<TransactionSearchResult> GetFilteredTransactions(TransactionSearchFilter filter, CancellationToken cancellationToken = default)
    {
        var page = filter.Page < 1 ? 1 : filter.Page;
        var pageSize = filter.PageSize < 1 ? 10 : Math.Min(filter.PageSize, 100);

        var query = _dbContext.TransactionHistories
            .AsNoTracking()
            .Include(x => x.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.UserId))
        {
            query = query.Where(x => x.UserId == filter.UserId);
        }

        if (!string.IsNullOrWhiteSpace(filter.UserKeyword))
        {
            var keyword = filter.UserKeyword.Trim();
            query = query.Where(x =>
                x.UserId.Contains(keyword) ||
                (x.User.Email != null && x.User.Email.Contains(keyword)) ||
                x.User.FirstName.Contains(keyword) ||
                x.User.LastName.Contains(keyword));
        }

        if (filter.Type.HasValue)
        {
            query = query.Where(x => x.Type == filter.Type.Value);
        }

        if (filter.DateFrom.HasValue)
        {
            var from = filter.DateFrom.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(x => x.CreatedAt >= from);
        }

        if (filter.DateTo.HasValue)
        {
            var toExclusive = filter.DateTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(x => x.CreatedAt < toExclusive);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new TransactionSearchResult
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }
}