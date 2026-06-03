using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using time_banking.Helpers;
using time_banking.Models;
using time_banking.Models.Dtos;
using time_banking.Models.Enums;
using time_banking.Services;

namespace time_banking.Pages.Admin.Requests;

[Authorize(Roles = "Admin")]
public class IndexModel : PageModel
{
    private readonly IRequestService _requestService;
    private const int PageSize = 5;

    public IndexModel(IRequestService requestService)
    {
        _requestService = requestService;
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

        try
        {
            await _requestService.RemoveRequestAsync(Input.RequestId, Input.Reason, cancellationToken);
        }
        catch (InvalidOperationException)
        {
            return NotFound();
        }

        return RedirectToPage(new { Status, DateFrom, DateTo, UserKeyword, IsRemoved, page = CurrentPage });
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var result = await _requestService.GetFilteredRequests(new RequestSearchFilter
        {
            Status = Status,
            DateFrom = DateFrom,
            DateTo = DateTo,
            UserKeyword = UserKeyword,
            IsRemoved = IsRemoved,
            Page = CurrentPage,
            PageSize = PageSize
        }, cancellationToken);

        TotalCount = result.TotalCount;
        TotalPages = PaginationHelper.ComputeTotalPages(TotalCount, PageSize);

        var pageClamped = PaginationHelper.ClampPage(CurrentPage, TotalPages);
        if (pageClamped != CurrentPage)
        {
            result = await _requestService.GetFilteredRequests(new RequestSearchFilter
            {
                Status = Status,
                DateFrom = DateFrom,
                DateTo = DateTo,
                UserKeyword = UserKeyword,
                IsRemoved = IsRemoved,
                Page = pageClamped,
                PageSize = PageSize
            }, cancellationToken);
        }

        Requests = result.Items;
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
