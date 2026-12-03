```csharp
using CartNova.NotificationService.Models;
using CartNova.NotificationService.Services;
using NUnit.Framework;

namespace CartNova.NotificationService.Tests;

[TestFixture]
public class NotificationServiceTests
{
    private CartNova.NotificationService.Services.NotificationService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _service = new CartNova.NotificationService.Services.NotificationService();
    }

    [Test]
    public void CreateNotification_ShouldReturnPendingNotification()
    {
        var request = new CreateNotificationRequest
        {
            CustomerId = "CARTNOVA-CUST-001",
            Recipient = "customer@example.com",
            Subject = "Order confirmation",
            Message = "Your order has been confirmed.",
            Channel = NotificationChannel.Email
        };

        var result = _service.CreateNotification(request);

        Assert.That(result.NotificationId, Is.Not.EqualTo(Guid.Empty));
        Assert.That(result.Status, Is.EqualTo(NotificationStatus.Pending));
        Assert.That(result.CustomerId, Is.EqualTo(request.CustomerId));
        Assert.That(result.Channel, Is.EqualTo(NotificationChannel.Email));
    }

    [Test]
    public void GetAllNotifications_ShouldReturnCreatedNotifications()
    {
        var first = CreateRequest("CUST-001");
        var second = CreateRequest("CUST-002");

        _service.CreateNotification(first);
        _service.CreateNotification(second);

        var result = _service.GetAllNotifications();

        Assert.That(result, Has.Count.EqualTo(2));
    }

    [Test]
    public void GetNotificationById_ShouldReturnMatchingNotification()
    {
        var created = _service.CreateNotification(CreateRequest("CUST-001"));

        var result = _service.GetNotificationById(created.NotificationId);

        Assert.That(result.NotificationId, Is.EqualTo(created.NotificationId));
        Assert.That(result.CustomerId, Is.EqualTo("CUST-001"));
    }

    [Test]
    public void GetNotificationsByCustomer_ShouldReturnCustomerNotifications()
    {
        _service.CreateNotification(CreateRequest("CUST-001"));
        _service.CreateNotification(CreateRequest("CUST-001"));
        _service.CreateNotification(CreateRequest("CUST-002"));

        var result = _service.GetNotificationsByCustomer("CUST-001");

        Assert.That(result, Has.Count.EqualTo(2));
        Assert.That(result, Has.All.Matches<NotificationResponse>(
            notification => notification.CustomerId == "CUST-001"));
    }

    [Test]
    public void UpdateStatus_ShouldChangeNotificationStatus()
    {
        var created = _service.CreateNotification(CreateRequest("CUST-001"));

        var result = _service.UpdateStatus(
            created.NotificationId,
            NotificationStatus.Sent,
            null);

        Assert.That(result.Status, Is.EqualTo(NotificationStatus.Sent));
    }

    [Test]
    public void UpdateStatus_ShouldStoreFailureReason()
    {
        var created = _service.CreateNotification(CreateRequest("CUST-001"));

        var result = _service.UpdateStatus(
            created.NotificationId,
            NotificationStatus.Failed,
            "SMTP server unavailable");

        Assert.That(result.Status, Is.EqualTo(NotificationStatus.Failed));
        Assert.That(result.FailureReason, Is.EqualTo("SMTP server unavailable"));
    }

    [Test]
    public void GetNotificationById_ShouldThrowWhenNotFound()
    {
        Assert.Throws<KeyNotFoundException>(
            () => _service.GetNotificationById(Guid.NewGuid()));
    }

    [Test]
    public void UpdateStatus_ShouldRejectChangesAfterSent()
    {
        var created = _service.CreateNotification(CreateRequest("CUST-001"));

        _service.UpdateStatus(
            created.NotificationId,
            NotificationStatus.Sent,
            null);

        Assert.Throws<InvalidOperationException>(() =>
            _service.UpdateStatus(
                created.NotificationId,
                NotificationStatus.Failed,
                "Late failure"));
    }

    private static CreateNotificationRequest CreateRequest(string customerId)
    {
        return new CreateNotificationRequest
        {
            CustomerId = customerId,
            Recipient = "customer@example.com",
            Subject = "CartNova notification",
            Message = "Test notification message",
            Channel = NotificationChannel.Email
        };
    }
}
```
