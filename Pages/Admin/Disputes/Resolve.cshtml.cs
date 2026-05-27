using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Models;
using time_banking.Models.Enums;
using time_banking.Services;

namespace time_banking.Pages.Admin.Disputes;

[Authorize(Roles = "Admin")]
public class ResolveModel : PageModel
{
    private readonly AppDbContext _dbContext;
    private readonly ITransactionService _transactionService;

    public ResolveModel(AppDbContext dbContext, ITransactionService transactionService)
    {
        _dbContext = dbContext;
        _transactionService = transactionService;
    }

    public ServiceRequest RequestItem { get; private set; } = null!;
    public IReadOnlyList<TransactionHistory> LedgerEntries { get; private set; } = [];

    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty]
    public ResolutionInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostRefundAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await LoadAsync(cancellationToken);
            return Page();
        }

        var request = await _dbContext.ServiceRequests
            .AsTracking()
            .SingleOrDefaultAsync(x => x.Id == Id, cancellationToken);

        if (request is null)
        {
            return NotFound();
        }

        if (request.Status != RequestStatus.Disputed)
        {
            ModelState.AddModelError(string.Empty, "Only disputed requests can be resolved.");
            await LoadAsync(cancellationToken);
            return Page();
        }

        await _transactionService.RefundEscrow(request.CreatorId, request.Id, request.RequiredHours, cancellationToken);

        request.Status = RequestStatus.Canceled;
        request.DisputeResolvedAt = DateTime.UtcNow;
        request.DisputeResolutionNote = $"Refund to creator: {Input.AdminNote.Trim()}";
        await _dbContext.SaveChangesAsync(cancellationToken);

        return RedirectToPage("/Admin/Disputes/Index");
    }

    public async Task<IActionResult> OnPostForceCompleteAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await LoadAsync(cancellationToken);
            return Page();
        }

        var request = await _dbContext.ServiceRequests
            .AsTracking()
            .SingleOrDefaultAsync(x => x.Id == Id, cancellationToken);

        if (request is null)
        {
            return NotFound();
        }

        if (request.Status != RequestStatus.Disputed)
        {
            ModelState.AddModelError(string.Empty, "Only disputed requests can be resolved.");
            await LoadAsync(cancellationToken);
            return Page();
        }

        if (string.IsNullOrWhiteSpace(request.HelperId))
        {
            ModelState.AddModelError(string.Empty, "Cannot force complete without an assigned helper.");
            await LoadAsync(cancellationToken);
            return Page();
        }

        await _transactionService.CompleteTransfer(request.Id, cancellationToken);

        request.Status = RequestStatus.Completed;
        request.CompletedAt = DateTime.UtcNow;
        request.DisputeResolvedAt = DateTime.UtcNow;
        request.DisputeResolutionNote = $"Force complete to helper: {Input.AdminNote.Trim()}";
        await _dbContext.SaveChangesAsync(cancellationToken);

        return RedirectToPage("/Admin/Disputes/Index");
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        RequestItem = await _dbContext.ServiceRequests
            .AsNoTracking()
            .Include(x => x.Creator)
            .Include(x => x.Helper)
            .Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == Id, cancellationToken)
            ?? throw new InvalidOperationException("Disputed request not found.");

        LedgerEntries = await _dbContext.TransactionHistories
            .AsNoTracking()
            .Include(x => x.User)
            .Where(x => x.RequestId == Id)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public sealed class ResolutionInput
    {
        [Required]
        [MaxLength(1000)]
        public string AdminNote { get; set; } = string.Empty;
    }
}
