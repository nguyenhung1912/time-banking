using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using time_banking.Models;
using time_banking.Models.Enums;
using time_banking.Services;

namespace time_banking.Pages.Requests;

[Authorize]
public class MyRequestsModel : PageModel
{
    private readonly IRequestService _requestService;
    private readonly UserManager<AppUser> _userManager;

    public MyRequestsModel(IRequestService requestService, UserManager<AppUser> userManager)
    {
        _requestService = requestService;
        _userManager = userManager;
    }

    [BindProperty(SupportsGet = true)]
    public string? Status { get; set; }

    [BindProperty(SupportsGet = true, Name = "page")]
    public int PageNumber { get; set; } = 1;

    public IReadOnlyList<ServiceRequest> Requests { get; private set; } = [];
    public int TotalCount { get; private set; }
    public int TotalPages { get; private set; }
    public const int PageSize = 10;
    public RequestStatus? SelectedStatus { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        SelectedStatus = ParseStatus(Status);

        var result = await _requestService.GetFilteredRequests(new RequestSearchFilter
        {
            CreatorId = user.Id,
            Status = SelectedStatus,
            SortBy = "newest",
            Page = PageNumber,
            PageSize = PageSize
        });

        Requests = result.Items;
        TotalCount = result.TotalCount;
        TotalPages = (int)Math.Ceiling((double)TotalCount / PageSize);

        return Page();
    }

    public string BuildPageUrl(int page)
    {
        var parts = new List<string> { $"page={page}" };
        if (!string.IsNullOrWhiteSpace(Status))
        {
            parts.Add($"status={Uri.EscapeDataString(Status)}");
        }

        return $"/Requests/MyRequests?{string.Join("&", parts)}";
    }

    private static RequestStatus? ParseStatus(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return Enum.TryParse<RequestStatus>(value, true, out var status) ? status : null;
    }
}
