using Microsoft.AspNetCore.Identity;
using time_banking.Models;

namespace time_banking.Helpers;

public class BanCheckMiddleware
{
    private readonly RequestDelegate _next;

    public BanCheckMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, UserManager<AppUser> userManager, SignInManager<AppUser> signInManager)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var user = await userManager.GetUserAsync(context.User);
            if (user != null && user.IsBanned)
            {
                await signInManager.SignOutAsync();
                context.Response.Redirect("/Account/Login?banned=true");
                return;
            }
        }

        await _next(context);
    }
}
