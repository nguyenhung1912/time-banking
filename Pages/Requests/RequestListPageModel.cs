using Microsoft.AspNetCore.Identity;
using time_banking.Models;
using time_banking.Models.Enums;
using time_banking.Pages.Shared;

namespace time_banking.Pages.Requests;

public abstract class RequestListPageModel : AuthenticatedPageModel
{
    public const int PageSize = 6;

    protected RequestListPageModel(UserManager<AppUser> userManager)
        : base(userManager)
    {
    }

    protected abstract string PagePath { get; }

    protected static RequestStatus? ParseStatus(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return Enum.TryParse<RequestStatus>(value, ignoreCase: true, out var status)
            ? status
            : null;
    }

    public string BuildPageUrl(int page, string? status = null)
    {
        var parts = new List<string> { $"page={page}" };

        if (!string.IsNullOrWhiteSpace(status))
        {
            parts.Add($"status={Uri.EscapeDataString(status)}");
        }

        return $"{PagePath}?{string.Join("&", parts)}";
    }
}
