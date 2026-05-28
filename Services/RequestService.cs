using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Models;
using time_banking.Models.Enums;

namespace time_banking.Services;

public class RequestService : IRequestService
{
    private readonly AppDbContext _dbContext;
    private readonly ITransactionService _transactionService;
    private readonly INotificationService _notificationService;

    public RequestService(AppDbContext dbContext, ITransactionService transactionService, INotificationService notificationService)
    {
        _dbContext = dbContext;
        _transactionService = transactionService;
        _notificationService = notificationService;
    }

    public async Task<ServiceRequest> CreateRequest(string creatorId, int categoryId, string title, string description, string contactPhone, string address, decimal requiredHours, CancellationToken cancellationToken = default)
    {
        if (requiredHours < 1 || requiredHours > 24)
        {
            throw new ArgumentOutOfRangeException(nameof(requiredHours), "Required hours must be between 1 and 24.");
        }

        if (string.IsNullOrWhiteSpace(creatorId))
        {
            throw new ArgumentException("Creator id is required.", nameof(creatorId));
        }

        var creator = await _dbContext.Users
            .AsTracking()
            .SingleOrDefaultAsync(x => x.Id == creatorId, cancellationToken)
            ?? throw new InvalidOperationException("Creator does not exist.");

        if (creator.AvailableHours < requiredHours)
        {
            throw new InvalidOperationException("Insufficient available hours for escrow hold.");
        }

        var categoryExists = await _dbContext.Categories.AnyAsync(x => x.Id == categoryId, cancellationToken);
        if (!categoryExists)
        {
            throw new InvalidOperationException("Category does not exist.");
        }

        var request = new ServiceRequest
        {
            Title = title.Trim(),
            Description = description.Trim(),
            ContactPhone = contactPhone.Trim(),
            Address = address.Trim(),
            RequiredHours = requiredHours,
            Status = RequestStatus.Open,
            CreatorId = creatorId,
            CategoryId = categoryId,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.ServiceRequests.Add(request);
        await _dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            await _transactionService.CreateEscrowHold(creatorId, request.Id, requiredHours, cancellationToken);
        }
        catch
        {
            _dbContext.ServiceRequests.Remove(request);
            await _dbContext.SaveChangesAsync(cancellationToken);
            throw;
        }

        return request;
    }

    public async Task AcceptRequest(int requestId, string helperId, byte[] rowVersion, CancellationToken cancellationToken = default)
    {
        if (rowVersion is null || rowVersion.Length == 0)
        {
            throw new ArgumentException("RowVersion is required for concurrency handling.", nameof(rowVersion));
        }

        var request = await _dbContext.ServiceRequests
            .AsTracking()
            .SingleOrDefaultAsync(x => x.Id == requestId, cancellationToken)
            ?? throw new InvalidOperationException("Request not found.");

        if (request.Status != RequestStatus.Open)
        {
            throw new InvalidOperationException("Only open requests can be accepted.");
        }

        if (request.CreatorId == helperId)
        {
            throw new InvalidOperationException("Creator cannot accept their own request.");
        }

        request.HelperId = helperId;
        request.Status = RequestStatus.InProgress;
        request.AcceptedAt = DateTime.UtcNow;

        _dbContext.Entry(request).Property(x => x.RowVersion).OriginalValue = rowVersion;

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            await _notificationService.SendNotificationAsync(request.CreatorId, "Có người vừa nhận làm yêu cầu của bạn!", $"/Requests/Detail/{request.Id}", cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new InvalidOperationException("The request was already modified or accepted by another user.", ex);
        }
    }

    public async Task ReportCompletion(int requestId, string helperId, CancellationToken cancellationToken = default)
    {
        var request = await _dbContext.ServiceRequests
            .AsTracking()
            .SingleOrDefaultAsync(x => x.Id == requestId, cancellationToken)
            ?? throw new InvalidOperationException("Request not found.");

        if (request.Status != RequestStatus.InProgress)
        {
            throw new InvalidOperationException("Only in-progress requests can be marked as complete.");
        }

        if (!string.Equals(request.HelperId, helperId, StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException("Only the assigned helper can report completion.");
        }

        request.CompletionReportedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _notificationService.SendNotificationAsync(request.CreatorId, "Người nhận việc đã báo cáo hoàn thành công việc. Vui lòng kiểm tra và xác nhận!", $"/Requests/Detail/{request.Id}", cancellationToken);
    }

    public async Task ConfirmCompletion(int requestId, string creatorId, CancellationToken cancellationToken = default)
    {
        var request = await _dbContext.ServiceRequests
            .AsTracking()
            .SingleOrDefaultAsync(x => x.Id == requestId, cancellationToken)
            ?? throw new InvalidOperationException("Request not found.");

        if (request.Status != RequestStatus.InProgress)
        {
            throw new InvalidOperationException("Only in-progress requests can be confirmed as complete.");
        }

        if (!string.Equals(request.CreatorId, creatorId, StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException("Only the creator can confirm completion.");
        }

        if (request.CompletionReportedAt is null)
        {
            throw new InvalidOperationException("Helper has not reported completion yet.");
        }

        await _transactionService.CompleteTransfer(requestId, cancellationToken);

        request.Status = RequestStatus.Completed;
        request.CompletedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _notificationService.SendNotificationAsync(request.HelperId!, "Yêu cầu của bạn đã được xác nhận hoàn thành, điểm đã được cộng!", $"/Requests/Detail/{request.Id}", cancellationToken);
    }

    public async Task CancelRequest(int requestId, string userId, CancellationToken cancellationToken = default)
    {
        var request = await _dbContext.ServiceRequests
            .AsTracking()
            .SingleOrDefaultAsync(x => x.Id == requestId, cancellationToken)
            ?? throw new InvalidOperationException("Request not found.");

        if (!string.Equals(request.CreatorId, userId, StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException("Only the request creator can cancel.");
        }

        if (request.Status == RequestStatus.Open)
        {
            await _transactionService.RefundEscrow(request.CreatorId, request.Id, request.RequiredHours, cancellationToken);
            request.Status = RequestStatus.Canceled;
            await _dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        if (request.Status == RequestStatus.InProgress)
        {
            var isCreator = string.Equals(request.CreatorId, userId, StringComparison.Ordinal);
            var otherUserId = isCreator ? request.HelperId : request.CreatorId;

            await _transactionService.RefundEscrow(request.CreatorId, request.Id, request.RequiredHours, cancellationToken);
            request.Status = RequestStatus.Canceled;
            await _dbContext.SaveChangesAsync(cancellationToken);

            if (!string.IsNullOrEmpty(otherUserId))
            {
                await _notificationService.SendNotificationAsync(otherUserId, "Một yêu cầu đang thực hiện đã bị hủy bỏ.", $"/Requests/Detail/{request.Id}", cancellationToken);
            }
            return;
        }

        throw new InvalidOperationException("Only open or in-progress requests can be canceled.");
    }


    public async Task<ServiceRequest> GetRequestDetails(int requestId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ServiceRequests
            .AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.Creator)
            .Include(x => x.Helper)
            .Include(x => x.Category)
            .Include(x => x.Transactions)
            .Include(x => x.Ratings)
            .SingleOrDefaultAsync(x => x.Id == requestId, cancellationToken)
            ?? throw new InvalidOperationException("Request not found.");
    }

    public async Task<RequestSearchResult> GetFilteredRequests(RequestSearchFilter filter, CancellationToken cancellationToken = default)
    {
        var page = filter.Page < 1 ? 1 : filter.Page;
        var pageSize = filter.PageSize < 1 ? 10 : Math.Min(filter.PageSize, 100);

        var query = _dbContext.ServiceRequests
            .AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.Creator)
            .Include(x => x.Helper)
            .Include(x => x.Category)
            .Where(x => !x.IsRemoved)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var keyword = filter.Keyword.Trim();
            query = query.Where(x => x.Title.Contains(keyword) || x.Description.Contains(keyword));
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(x => x.CategoryId == filter.CategoryId.Value);
        }

        if (filter.Status.HasValue)
        {
            query = query.Where(x => x.Status == filter.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.CreatorId))
        {
            query = query.Where(x => x.CreatorId == filter.CreatorId);
        }

        if (!string.IsNullOrWhiteSpace(filter.HelperId))
        {
            query = query.Where(x => x.HelperId == filter.HelperId);
        }

        query = (filter.SortBy ?? "newest").ToLowerInvariant() switch
        {
            "hours_asc" => query.OrderBy(x => x.RequiredHours).ThenByDescending(x => x.CreatedAt),
            "hours_desc" => query.OrderByDescending(x => x.RequiredHours).ThenByDescending(x => x.CreatedAt),
            _ => query.OrderByDescending(x => x.CreatedAt)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new RequestSearchResult
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }
}
