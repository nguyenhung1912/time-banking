using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using time_banking.Models;

namespace time_banking.Pages.Shared;

public abstract class AuthenticatedPageModel : PageModel
{
    protected readonly UserManager<AppUser> _userManager;

    protected AuthenticatedPageModel(UserManager<AppUser> userManager)
    {
        _userManager = userManager;
    }

    protected async Task<string?> GetCurrentUserIdAsync(CancellationToken cancellationToken = default)
    {
        var user = await _userManager.GetUserAsync(User);
        return user?.Id;
    }
}
