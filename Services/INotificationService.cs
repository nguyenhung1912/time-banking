using time_banking.Models;

namespace time_banking.Services;

public interface INotificationService
{
    Task SendNotificationAsync(string userId, string message, string? link = null, CancellationToken cancellationToken = default);
    Task<List<Notification>> GetUnreadNotificationsAsync(string userId, int count = 5, CancellationToken cancellationToken = default);
    Task<int> GetUnreadCountAsync(string userId, CancellationToken cancellationToken = default);
    Task MarkAsReadAsync(int notificationId, string userId, CancellationToken cancellationToken = default);
    Task MarkAllAsReadAsync(string userId, CancellationToken cancellationToken = default);
}
