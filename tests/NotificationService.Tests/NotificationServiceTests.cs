
using CartNova.NotificationService.Models;
using CartNova.NotificationService.Services;
using NUnit.Framework;

namespace CartNova.NotificationService.Tests;

[TestFixture]
public class NotificationServiceTests
{
    private NotificationService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _service = new NotificationService();
    }

    private static CreateNotificationRequest CreateRequest(
        string customerId = "CARTNOVA-CUST-001")
    {
        return new CreateNotificationRequest
        {
            CustomerId = customerId,
            Recipient = "customer@example.com",
            Subject = "Order Confirmation",
            Message = "Your CartNova order has been confirmed.",
            Channel = NotificationChannel.Email
        };
    }

    [Test]
    public void CreateNotification_ShouldReturnPendingNotification()
    {
        var result = _service.CreateNotification(CreateRequest());

        Assert.That(result.NotificationId, Is.Not.EqualTo(Guid.Empty));
        Assert.That(result.CustomerId, Is.EqualTo("CARTNOVA-CUST-001"));
        Assert.That(result.Status, Is.EqualTo(NotificationStatus.Pending));
        Assert.That(result.Channel, Is.EqualTo(NotificationChannel.Email));
    }

    [Test]
    public void GetAllNotifications_ShouldReturnCreatedNotifications()
    {
        _service.CreateNotification(CreateRequest());
        _service.CreateNotification(CreateRequest("CARTNOVA-CUST-002"));

        var result = _service.GetAllNotifications();

        Assert.That(result, Has.Count.EqualTo(2));
    }

    [Test]
    public void GetNotificationById_ShouldReturnMatchingNotification()
    {
        var created = _service.CreateNotification(CreateRequest());

        var result = _service.GetNotificationById(created.NotificationId);

        Assert.That(result.NotificationId, Is.EqualTo(created.NotificationId));
        Assert.That(result.Recipient, Is.EqualTo("customer@example.com"));
    }

    [Test]
    public void GetNotificationsByCustomer_ShouldReturnCustomerNotifications()
    {
        _service.CreateNotification(CreateRequest());
        _service.CreateNotification(CreateRequest());
        _service.CreateNotification(CreateRequest("CARTNOVA-CUST-002"));

        var result = _service.GetNotificationsByCustomer(
            "CARTNOVA-CUST-001");

        Assert.That(result, Has.Count.EqualTo(2));
        Assert.That(
            result.All(n => n.CustomerId == "CARTNOVA-CUST-001"),
            Is.True);
    }

    [Test]
    public void UpdateStatus_ShouldChangeNotificationStatus()
    {
        var created = _service.CreateNotification(CreateRequest());

        var result = _service.UpdateStatus(
            created.NotificationId,
            NotificationStatus.Sent);

        Assert.That(result.Status, Is.EqualTo(NotificationStatus.Sent));
        Assert.That(result.FailureReason, Is.Null);
    }

    [Test]
    public void UpdateStatus_ShouldStoreFailureReason()
    {
        var created = _service.CreateNotification(CreateRequest());

        var result = _service.UpdateStatus(
            created.NotificationId,
            NotificationStatus.Failed,
            "Email delivery failed.");

        Assert.That(result.Status, Is.EqualTo(NotificationStatus.Failed));
        Assert.That(
            result.FailureReason,
            Is.EqualTo("Email delivery failed."));
    }

    [Test]
    public void GetNotificationById_ShouldThrowWhenNotFound()
    {
        Assert.Throws<KeyNotFoundException>(() =>
            _service.GetNotificationById(Guid.NewGuid()));
    }

    [Test]
    public void UpdateStatus_ShouldRejectChangesAfterSent()
    {
        var created = _service.CreateNotification(CreateRequest());

        _service.UpdateStatus(
            created.NotificationId,
            NotificationStatus.Sent);

        Assert.Throws<InvalidOperationException>(() =>
            _service.UpdateStatus(
                created.NotificationId,
                NotificationStatus.Failed,
                "Late failure"));
    }
}
