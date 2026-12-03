
using System.Collections.Concurrent;
using CartNova.NotificationService.Models;

namespace CartNova.NotificationService.Services;

public class NotificationService : INotificationService
{
    private readonly ConcurrentDictionary<Guid, Notification> _notifications = new();

    public NotificationResponse CreateNotification(
        CreateNotificationRequest request)
    {
        var now = DateTime.UtcNow;

        var notification = new Notification
        {
            NotificationId = Guid.NewGuid(),
            CustomerId = request.CustomerId,
            Recipient = request.Recipient,
            Subject = request.Subject,
            Message = request.Message,
            Channel = request.Channel,
            Status = NotificationStatus.Pending,
            CreatedAt = now,
            UpdatedAt = now
        };

        _notifications.TryAdd(
            notification.NotificationId,
            notification);

        return MapToResponse(notification);
    }

    public IReadOnlyCollection<NotificationResponse> GetAllNotifications()
    {
        return _notifications.Values
            .OrderByDescending(n => n.CreatedAt)
            .Select(MapToResponse)
            .ToList();
    }

    public NotificationResponse GetNotificationById(Guid notificationId)
    {
        if (!_notifications.TryGetValue(notificationId, out var notification))
        {
            throw new KeyNotFoundException(
                $"Notification {notificationId} was not found.");
        }

        return MapToResponse(notification);
    }

    public IReadOnlyCollection<NotificationResponse> GetNotificationsByCustomer(
        string customerId)
    {
        return _notifications.Values
            .Where(n => n.CustomerId.Equals(
                customerId,
                StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(n => n.CreatedAt)
            .Select(MapToResponse)
            .ToList();
    }

    public NotificationResponse UpdateStatus(
        Guid notificationId,
        NotificationStatus status,
        string? failureReason = null)
    {
        if (!_notifications.TryGetValue(notificationId, out var notification))
        {
            throw new KeyNotFoundException(
                $"Notification {notificationId} was not found.");
        }

        lock (notification)
        {
            if (notification.Status is NotificationStatus.Sent
                or NotificationStatus.Failed)
            {
                throw new InvalidOperationException(
                    $"Notification is already in terminal state: {notification.Status}.");
            }

            notification.Status = status;
            notification.FailureReason =
                status == NotificationStatus.Failed ? failureReason : null;
            notification.UpdatedAt = DateTime.UtcNow;

            return MapToResponse(notification);
        }
    }

    private static NotificationResponse MapToResponse(
        Notification notification)
    {
        return new NotificationResponse
        {
            NotificationId = notification.NotificationId,
            CustomerId = notification.CustomerId,
            Recipient = notification.Recipient,
            Subject = notification.Subject,
            Channel = notification.Channel,
            Status = notification.Status,
            FailureReason = notification.FailureReason,
            CreatedAt = notification.CreatedAt,
            UpdatedAt = notification.UpdatedAt
        };
    }
}
