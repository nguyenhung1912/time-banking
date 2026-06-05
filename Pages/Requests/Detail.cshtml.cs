using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using time_banking.Models;
using time_banking.Models.Enums;
using time_banking.Pages.Shared;
using time_banking.Services;
using time_banking.Helpers;

namespace time_banking.Pages.Requests;

public class DetailModel : AuthenticatedPageModel
{
    private readonly IRequestService _requestService;

    public DetailModel(IRequestService requestService, UserManager<AppUser> userManager)
        : base(userManager)
    {
        _requestService = requestService;
    }

    public ServiceRequest RequestItem { get; private set; } = null!;
    public string? CurrentUserId { get; private set; }


    public bool IsCreator => CurrentUserId is not null && RequestItem.CreatorId == CurrentUserId;
    public bool IsHelper => CurrentUserId is not null && RequestItem.HelperId == CurrentUserId;
    public bool CanAccept => CurrentUserId is not null && !IsCreator && !IsHelper && RequestItem.Status == RequestStatus.Open;
    public bool CanCancelOpen => IsCreator && RequestItem.Status == RequestStatus.Open;
    public bool CanMarkFinished => IsHelper && RequestItem.Status == RequestStatus.InProgress;
    public bool CanConfirmCompletion => IsCreator && RequestItem.Status == RequestStatus.InProgress && RequestItem.CompletionReportedAt.HasValue;
    public bool CanRequestCancelInProgress => IsCreator && RequestItem.Status == RequestStatus.InProgress && !RequestItem.CompletionReportedAt.HasValue;
    public bool CanWithdraw => IsHelper && RequestItem.Status == RequestStatus.InProgress;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        await LoadAsync(id);
        return Page();
    }

    public async Task<IActionResult> OnPostAcceptAsync(int id, string rowVersion)
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Challenge();
        }

        try
        {
            var parsed = Convert.FromBase64String(rowVersion);
            await _requestService.AcceptRequest(id, currentUserId, parsed);
            this.Success("Đã nhận công việc thành công.");
        }
        catch (FormatException)
        {
            this.Error("Phiên bản yêu cầu không hợp lệ. Vui lòng tải lại trang.");
        }
        catch (InvalidOperationException ex)
        {
            if (ex.Message.Contains("already modified", StringComparison.OrdinalIgnoreCase) ||
                ex.Message.Contains("already accepted", StringComparison.OrdinalIgnoreCase))
            {
                this.Warning("Công việc này đã có người nhận.");
            }
            else
            {
                this.Error(ex.Message);
            }
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }

        return RedirectToPage("/Requests/Detail", new { id });
    }

    public async Task<IActionResult> OnPostCancelAsync(int id)
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Challenge();
        }

        try
        {
            await _requestService.CancelRequest(id, currentUserId);
            this.Success("Đã hủy yêu cầu.");
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            this.Error(ex.Message);
        }

        return RedirectToPage("/Requests/Detail", new { id });
    }

    public async Task<IActionResult> OnPostMarkFinishedAsync(int id)
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Challenge();
        }

        try
        {
            await _requestService.ReportCompletion(id, currentUserId);
            this.Success("Đã đánh dấu hoàn thành. Đang chờ người đăng xác nhận.");
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            this.Error(ex.Message);
        }

        return RedirectToPage("/Requests/Detail", new { id });
    }

    public async Task<IActionResult> OnPostConfirmCompletionAsync(int id)
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Challenge();
        }

        try
        {
            await _requestService.ConfirmCompletion(id, currentUserId);
            this.Success("Đã xác nhận hoàn thành. Số giờ đã được chuyển.");
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            this.Error(ex.Message);
        }

        return RedirectToPage("/Requests/Detail", new { id });
    }

    public async Task<IActionResult> OnPostWithdrawAsync(int id)
    {
        var currentUserId = GetCurrentUserId();
        if (currentUserId is null)
        {
            return Challenge();
        }

        try
        {
            await _requestService.WithdrawRequest(id, currentUserId);
            this.Success("Đã hủy nhận công việc thành công.");
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            this.Error(ex.Message);
        }

        return RedirectToPage("/Requests/Detail", new { id });
    }

    private async Task LoadAsync(int id)
    {
        RequestItem = await _requestService.GetRequestDetails(id);
        CurrentUserId = GetCurrentUserId();
    }


}
