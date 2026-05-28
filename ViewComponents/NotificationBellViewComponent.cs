using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using time_banking.Models;
using time_banking.Services;

namespace time_banking.ViewComponents;

public class NotificationBellViewComponent : ViewComponent
{
    private readonly INotificationService _notificationService;
    private readonly UserManager<AppUser> _userManager;

    public NotificationBellViewComponent(INotificationService notificationService, UserManager<AppUser> userManager)
    {
        _notificationService = notificationService;
        _userManager = userManager;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return Content(string.Empty);
        }

        var user = await _userManager.GetUserAsync(UserClaimsPrincipal);
        if (user == null)
        {
            return Content(string.Empty);
        }

        var unreadCount = await _notificationService.GetUnreadCountAsync(user.Id);
        var recentNotifications = await _notificationService.GetUnreadNotificationsAsync(user.Id, 5);

        var model = new NotificationBellViewModel
        {
            UnreadCount = unreadCount,
            RecentNotifications = recentNotifications
        };

        return View(model);
    }
}

public class NotificationBellViewModel
{
    public int UnreadCount { get; set; }
    public List<Notification> RecentNotifications { get; set; } = new();
}
