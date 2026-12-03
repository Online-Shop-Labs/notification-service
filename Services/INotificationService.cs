
using CartNova.NotificationService.Models;

namespace CartNova.NotificationService.Services;

public interface INotificationService
{
    NotificationResponse CreateNotification(
        CreateNotificationRequest request);

    IReadOnlyCollection<NotificationResponse> GetAllNotifications();

    NotificationResponse GetNotificationById(Guid notificationId);

    IReadOnlyCollection<NotificationResponse> GetNotificationsByCustomer(
        string customerId);

    NotificationResponse UpdateStatus(
        Guid notificationId,
        NotificationStatus status,
        string? failureReason = null);
}
