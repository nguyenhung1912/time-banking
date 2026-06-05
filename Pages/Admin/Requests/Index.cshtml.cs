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
    public int CurrentPage { get; set; } = 1;

    public IReadOnlyList<ServiceRequest> Requests { get; private set; } = [];
    public int TotalCount { get; private set; }
    public int TotalPages { get; private set; }

    public async Task OnGetAsync([FromQuery(Name = "page")] int page = 1, CancellationToken cancellationToken = default)
    {
        CurrentPage = page < 1 ? 1 : page;
        await LoadAsync(cancellationToken);
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var result = await _requestService.GetFilteredRequests(new RequestSearchFilter
        {
            Status = Status,
            DateFrom = DateFrom,
            DateTo = DateTo,
            UserKeyword = UserKeyword,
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

        ViewData["BaseUrl"] = "/Admin/Requests/Index" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");
        ViewData["CurrentPage"] = CurrentPage;
        ViewData["TotalPages"] = TotalPages;
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            await _requestService.RemoveRequestAsync(id, "Bị xóa bởi Quản trị viên", cancellationToken);
            this.Success("Xóa yêu cầu thành công.");
        }
        catch (Exception ex)
        {
            this.Error(ex.Message);
        }

        return RedirectToPage("/Admin/Requests/Index", new
        {
            status = Status,
            dateFrom = DateFrom?.ToString("yyyy-MM-dd"),
            dateTo = DateTo?.ToString("yyyy-MM-dd"),
            userKeyword = UserKeyword,
            page = CurrentPage
        });
    }
}
