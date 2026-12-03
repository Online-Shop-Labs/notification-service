
using System.ComponentModel.DataAnnotations;

namespace CartNova.NotificationService.Models;

public class CreateNotificationRequest
{
    [Required]
    [StringLength(100)]
    public string CustomerId { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Recipient { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    [StringLength(5000)]
    public string Message { get; set; } = string.Empty;

    [Required]
    public NotificationChannel Channel { get; set; }
}
