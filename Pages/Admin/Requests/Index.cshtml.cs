using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Helpers;
using time_banking.Models;
using time_banking.Models.Enums;
using time_banking.Services;

namespace time_banking.Pages.Admin.Requests;

[Authorize(Roles = "Admin")]
public class IndexModel : PageModel
{
    private readonly AppDbContext _dbContext;
    private readonly ITransactionService _transactionService;
    private const int PageSize = 5;

    public IndexModel(AppDbContext dbContext, ITransactionService transactionService)
    {
        _dbContext = dbContext;
        _transactionService = transactionService;
    }

    [BindProperty(SupportsGet = true)]
    public RequestStatus? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? DateFrom { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? DateTo { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? UserKeyword { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool? IsRemoved { get; set; }

    [BindProperty(SupportsGet = true)]
    public int CurrentPage { get; set; } = 1;

    [BindProperty]
    public RemoveInput Input { get; set; } = new();

    public IReadOnlyList<ServiceRequest> Requests { get; private set; } = [];
    public int TotalCount { get; private set; }
    public int TotalPages { get; private set; }

    public async Task OnGetAsync([FromQuery(Name = "page")] int page = 1, CancellationToken cancellationToken = default)
    {
        CurrentPage = page < 1 ? 1 : page;
        await LoadAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostRemoveAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await LoadAsync(cancellationToken);
            return Page();
        }

        var request = await _dbContext.ServiceRequests
            .SingleOrDefaultAsync(x => x.Id == Input.RequestId, cancellationToken);

        if (request is null)
        {
            return NotFound();
        }

        if (request.Status == RequestStatus.Open || request.Status == RequestStatus.InProgress)
        {
            await _transactionService.RefundEscrow(request.CreatorId, request.Id, request.RequiredHours, cancellationToken);
            request.Status = RequestStatus.Canceled;
        }

        request.IsRemoved = true;
        request.RemovedAt = DateTime.UtcNow;
        request.RemovedReason = Input.Reason.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return RedirectToPage(new { Status, DateFrom, DateTo, UserKeyword, IsRemoved, page = CurrentPage });
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var query = _dbContext.ServiceRequests
            .AsNoTracking()
            .Include(x => x.Creator)
            .Include(x => x.Helper)
            .Include(x => x.Category)
            .AsQueryable();

        if (Status.HasValue)
        {
            query = query.Where(x => x.Status == Status.Value);
        }

        if (DateFrom.HasValue)
        {
            var from = DateFrom.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(x => x.CreatedAt >= from);
        }

        if (DateTo.HasValue)
        {
            var toExclusive = DateTo.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(x => x.CreatedAt < toExclusive);
        }

        if (!string.IsNullOrWhiteSpace(UserKeyword))
        {
            var keyword = UserKeyword.Trim();
            query = query.Where(x =>
                x.Creator.Email!.Contains(keyword) ||
                x.Creator.FirstName.Contains(keyword) ||
                x.Creator.LastName.Contains(keyword) ||
                (x.Helper != null && x.Helper.Email!.Contains(keyword)) ||
                (x.Helper != null && x.Helper.FirstName.Contains(keyword)) ||
                (x.Helper != null && x.Helper.LastName.Contains(keyword)));
        }

        if (IsRemoved.HasValue)
        {
            query = query.Where(x => x.IsRemoved == IsRemoved.Value);
        }

        TotalCount = await query.CountAsync(cancellationToken);
        TotalPages = PaginationHelper.ComputeTotalPages(TotalCount, PageSize);

        var pageClamped = PaginationHelper.ClampPage(CurrentPage, TotalPages);

        Requests = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((pageClamped - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        CurrentPage = pageClamped;

        var queryParams = new List<string>();
        if (Status.HasValue) queryParams.Add($"status={Status.Value}");
        if (DateFrom.HasValue) queryParams.Add($"dateFrom={DateFrom.Value:yyyy-MM-dd}");
        if (DateTo.HasValue) queryParams.Add($"dateTo={DateTo.Value:yyyy-MM-dd}");
        if (!string.IsNullOrWhiteSpace(UserKeyword)) queryParams.Add($"userKeyword={Uri.EscapeDataString(UserKeyword)}");
        if (IsRemoved.HasValue) queryParams.Add($"isRemoved={IsRemoved.Value}");

        ViewData["BaseUrl"] = "/Admin/Requests/Index" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");
        ViewData["CurrentPage"] = CurrentPage;
        ViewData["TotalPages"] = TotalPages;
    }

    public sealed class RemoveInput
    {
        [Required]
        public int RequestId { get; set; }

        [Required]
        [MaxLength(500)]
        public string Reason { get; set; } = string.Empty;
    }
}
