using Application.Models;

namespace Application.Entities;

public class EmailNotificationEntity : IEmailNotificationResult
{
    public Guid EmailNotificationId { get; set; }
    public Guid NotificationId { get; set; }
    public Guid? EmailMessageId { get; set; }
    public string? ToAddress { get; set; }
    public string? FromAddress { get; set; }
    public string? Subject { get; set; }
    public EmailStatus? Status { get; set; }
    public Guid ApplicationId { get; set; }
    public string? ExternalTenantId { get; set; }
    public DateTimeOffset? CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
