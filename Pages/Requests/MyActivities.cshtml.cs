using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using time_banking.Helpers;
using time_banking.Models;
using time_banking.Models.Dtos;
using time_banking.Models.Enums;
using time_banking.Pages.Shared;
using time_banking.Services;

namespace time_banking.Pages.Requests;

[Authorize]
public class MyActivitiesModel : AuthenticatedPageModel
{
    private readonly IRequestService _requestService;
    public const int PageSize = 6;

    public MyActivitiesModel(IRequestService requestService, UserManager<AppUser> userManager)
        : base(userManager)
    {
        _requestService = requestService;
    }

    protected string PagePath => "/Requests/MyActivities";

    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public string Role { get; set; } = "creator"; // "creator" or "helper"

    [BindProperty(SupportsGet = true)]
    public int CurrentPage { get; set; } = 1;

    public IReadOnlyList<ServiceRequest> Requests { get; private set; } = [];
    public int TotalCount { get; private set; }
    public int TotalPages { get; private set; }
    public RequestStatus? SelectedStatus { get; private set; }

    public async Task<IActionResult> OnGetAsync([FromQuery(Name = "page")] int page = 1)
    {
        CurrentPage = page < 1 ? 1 : page;
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Challenge();
        }

        SelectedStatus = ParseStatus(Status);

        var isHelper = string.Equals(Role, "helper", StringComparison.OrdinalIgnoreCase);
        if (!isHelper)
        {
            Role = "creator";
        }

        var filter = new RequestSearchFilter
        {
            Status = SelectedStatus,
            SortBy = "newest",
            Page = CurrentPage,
            PageSize = PageSize,
            HelperId = isHelper ? userId : null,
            CreatorId = !isHelper ? userId : null
        };

        var result = await _requestService.GetFilteredRequests(filter);

        Requests = result.Items;
        TotalCount = result.TotalCount;
        TotalPages = PaginationHelper.ComputeTotalPages(TotalCount, PageSize);

        var query = new List<string> { $"role={Role}" };
        if (!string.IsNullOrWhiteSpace(Status))
        {
            query.Add($"status={Uri.EscapeDataString(Status)}");
        }
        ViewData["BaseUrl"] = $"{PagePath}?" + string.Join("&", query);
        ViewData["CurrentPage"] = CurrentPage;
        ViewData["TotalPages"] = TotalPages;

        return Page();
    }

    public string BuildTabUrl(string role)
    {
        var parts = new List<string> { $"role={role}" };

        if (!string.IsNullOrWhiteSpace(Status))
        {
            parts.Add($"status={Uri.EscapeDataString(Status)}");
        }

        return $"{PagePath}?{string.Join("&", parts)}";
    }

    private static RequestStatus? ParseStatus(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return Enum.TryParse<RequestStatus>(value, ignoreCase: true, out var status)
            ? status
            : null;
    }
}
