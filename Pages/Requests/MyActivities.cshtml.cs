using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using time_banking.Helpers;
using time_banking.Models;
using time_banking.Models.Dtos;
using time_banking.Models.Enums;
using time_banking.Services;

namespace time_banking.Pages.Requests;

[Authorize]
public class MyActivitiesModel : RequestListPageModel
{
    private readonly IRequestService _requestService;

    public MyActivitiesModel(IRequestService requestService, UserManager<AppUser> userManager)
        : base(userManager)
    {
        _requestService = requestService;
    }

    protected override string PagePath => "/Requests/MyActivities";

    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; }

    [BindProperty(SupportsGet = true)]
    public string Role { get; set; } = "creator"; // "creator" or "helper"

    [BindProperty(SupportsGet = true, Name = "page")]
    public int PageNumber { get; set; } = 1;

    public IReadOnlyList<ServiceRequest> Requests { get; private set; } = [];
    public int TotalCount { get; private set; }
    public int TotalPages { get; private set; }
    public RequestStatus? SelectedStatus { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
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
            Page = PageNumber,
            PageSize = PageSize,
            HelperId = isHelper ? user.Id : null,
            CreatorId = !isHelper ? user.Id : null
        };

        var result = await _requestService.GetFilteredRequests(filter);

        Requests = result.Items;
        TotalCount = result.TotalCount;
        TotalPages = PaginationHelper.ComputeTotalPages(TotalCount, PageSize);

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

    public new string BuildPageUrl(int page, string? status = null)
    {
        var parts = new List<string> { $"role={Role}", $"page={page}" };

        if (!string.IsNullOrWhiteSpace(status))
        {
            parts.Add($"status={Uri.EscapeDataString(status)}");
        }

        return $"{PagePath}?{string.Join("&", parts)}";
    }
}
