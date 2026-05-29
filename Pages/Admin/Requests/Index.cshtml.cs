using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Helpers;
using time_banking.Models;
using time_banking.Models.Enums;

namespace time_banking.Pages.Admin.Requests;

[Authorize(Roles = "Admin")]
public class IndexModel : PageModel
{
    private readonly AppDbContext _dbContext;
    private const int PageSize = 5;

    public IndexModel(AppDbContext dbContext)
    {
        _dbContext = dbContext;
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
    public int PageNumber { get; set; } = 1;

    [BindProperty]
    public RemoveInput Input { get; set; } = new();

    public IReadOnlyList<ServiceRequest> Requests { get; private set; } = [];
    public int TotalCount { get; private set; }
    public int TotalPages { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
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

        request.IsRemoved = true;
        request.RemovedAt = DateTime.UtcNow;
        request.RemovedReason = Input.Reason.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return RedirectToPage(new { Status, DateFrom, DateTo, UserKeyword, IsRemoved, PageNumber });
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

        var page = PaginationHelper.ClampPage(PageNumber, TotalPages);

        Requests = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        PageNumber = page;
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
