
using System.ComponentModel.DataAnnotations;
using CartNova.NotificationService.Models;
using CartNova.NotificationService.Services;
using Microsoft.AspNetCore.Mvc;

namespace CartNova.NotificationService.Controllers;

[ApiController]
[Route("api/notifications")]
public class NotificationController : ControllerBase
{
    private readonly INotificationService _notificationService;

    public NotificationController(
        INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpPost]
    public ActionResult<NotificationResponse> Create(
        [FromBody] CreateNotificationRequest request)
    {
        var notification =
            _notificationService.CreateNotification(request);

        return CreatedAtAction(
            nameof(GetById),
            new { notificationId = notification.NotificationId },
            notification);
    }

    [HttpGet]
    public ActionResult<IReadOnlyCollection<NotificationResponse>> GetAll()
    {
        return Ok(_notificationService.GetAllNotifications());
    }

    [HttpGet("{notificationId:guid}")]
    public ActionResult<NotificationResponse> GetById(
        Guid notificationId)
    {
        try
        {
            return Ok(
                _notificationService.GetNotificationById(notificationId));
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { error = exception.Message });
        }
    }

    [HttpGet("customer/{customerId}")]
    public ActionResult<IReadOnlyCollection<NotificationResponse>>
        GetByCustomer(string customerId)
    {
        return Ok(
            _notificationService.GetNotificationsByCustomer(customerId));
    }

    [HttpPatch("{notificationId:guid}/status")]
    public ActionResult<NotificationResponse> UpdateStatus(
        Guid notificationId,
        [FromBody] UpdateNotificationStatusRequest request)
    {
        try
        {
            var notification = _notificationService.UpdateStatus(
                notificationId,
                request.Status!.Value,
                request.FailureReason);

            return Ok(notification);
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { error = exception.Message });
        }
        catch (InvalidOperationException exception)
        {
            return BadRequest(new { error = exception.Message });
        }
    }
}

public class UpdateNotificationStatusRequest
{
    [Required]
    public NotificationStatus? Status { get; set; }

    [StringLength(500)]
    public string? FailureReason { get; set; }
}
