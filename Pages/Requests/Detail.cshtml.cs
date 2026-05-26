using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using time_banking.Models;
using time_banking.Models.Enums;
using time_banking.Services;

namespace time_banking.Pages.Requests;

public class DetailModel : PageModel
{
    private readonly IRequestService _requestService;
    private readonly UserManager<AppUser> _userManager;

    public DetailModel(IRequestService requestService, UserManager<AppUser> userManager)
    {
        _requestService = requestService;
        _userManager = userManager;
    }

    public ServiceRequest RequestItem { get; private set; } = null!;
    public string? CurrentUserId { get; private set; }

    [TempData]
    public string? ToastMessage { get; set; }

    [TempData]
    public string? ToastType { get; set; }

    public bool IsCreator => CurrentUserId is not null && RequestItem.CreatorId == CurrentUserId;
    public bool IsHelper => CurrentUserId is not null && RequestItem.HelperId == CurrentUserId;
    public bool CanAccept => CurrentUserId is not null && !IsCreator && !IsHelper && RequestItem.Status == RequestStatus.Open;
    public bool CanCancelOpen => IsCreator && RequestItem.Status == RequestStatus.Open;
    public bool CanMarkFinished => IsHelper && RequestItem.Status == RequestStatus.InProgress;
    public bool CanConfirmCompletion => IsCreator && RequestItem.Status == RequestStatus.InProgress && RequestItem.CompletionReportedAt.HasValue;
    public bool CanDispute => IsCreator && RequestItem.Status == RequestStatus.InProgress && RequestItem.CompletionReportedAt.HasValue;
    public bool CanRequestCancelInProgress => IsCreator && RequestItem.Status == RequestStatus.InProgress && !RequestItem.CompletionReportedAt.HasValue;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        await LoadAsync(id);
        return Page();
    }

    public async Task<IActionResult> OnPostAcceptAsync(int id, string rowVersion)
    {
        var currentUserId = await GetCurrentUserIdAsync();
        if (currentUserId is null)
        {
            return Challenge();
        }

        try
        {
            var parsed = Convert.FromBase64String(rowVersion);
            await _requestService.AcceptRequest(id, currentUserId, parsed);
            SetToast("Task accepted successfully.", "success");
        }
        catch (FormatException)
        {
            SetToast("Invalid request version.", "danger");
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message.Contains("already modified", StringComparison.OrdinalIgnoreCase) ||
                ex.Message.Contains("already accepted", StringComparison.OrdinalIgnoreCase))
            {
                SetToast("Task already taken.", "warning");
            }
            else
            {
                SetToast(ex.Message, "danger");
            }
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostCancelAsync(int id)
    {
        var currentUserId = await GetCurrentUserIdAsync();
        if (currentUserId is null)
        {
            return Challenge();
        }

        try
        {
            await _requestService.CancelRequest(id, currentUserId);
            SetToast("Request canceled.", "success");
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            SetToast(ex.Message, "danger");
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostMarkFinishedAsync(int id)
    {
        var currentUserId = await GetCurrentUserIdAsync();
        if (currentUserId is null)
        {
            return Challenge();
        }

        try
        {
            await _requestService.ReportCompletion(id, currentUserId);
            SetToast("Marked as finished. Waiting for creator confirmation.", "success");
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            SetToast(ex.Message, "danger");
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostConfirmCompletionAsync(int id)
    {
        var currentUserId = await GetCurrentUserIdAsync();
        if (currentUserId is null)
        {
            return Challenge();
        }

        try
        {
            await _requestService.ConfirmCompletion(id, currentUserId);
            SetToast("Completion confirmed. Hours transferred.", "success");
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            SetToast(ex.Message, "danger");
        }

        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostDisputeAsync(int id)
    {
        var currentUserId = await GetCurrentUserIdAsync();
        if (currentUserId is null)
        {
            return Challenge();
        }

        try
        {
            await _requestService.DisputeRequest(id, currentUserId);
            SetToast("Request moved to dispute.", "warning");
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            SetToast(ex.Message, "danger");
        }

        return RedirectToPage(new { id });
    }

    private async Task LoadAsync(int id)
    {
        RequestItem = await _requestService.GetRequestDetails(id);
        CurrentUserId = await GetCurrentUserIdAsync();
    }

    private async Task<string?> GetCurrentUserIdAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        return user?.Id;
    }

    private void SetToast(string message, string type)
    {
        TempData["Toast.Message"] = message;
        TempData["Toast.Type"] = type;
    }
}

