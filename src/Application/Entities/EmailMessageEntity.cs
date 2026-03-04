using Application.Models;

namespace Application.Entities;

public class EmailMessageEntity
{
    public Guid EmailMessageId { get; set; }
    public Guid? NotificationId { get; set; }
    public string? FromAddress { get; set; }
    public string? ToAddress { get; set; }
    // GraphQL alias: schema field "recipientAddress" maps to this property
    public string? RecipientAddress => ToAddress;
    public string? ExternalUserId { get; set; }
    public string? MessageId { get; set; }
    public string? Subject { get; set; }
    public string? Body { get; set; }
    public EmailStatus? Status { get; set; }
    public DateTimeOffset? StatusDateTime { get; set; }
    public Guid ApplicationId { get; set; }
    public string? ExternalTenantId { get; set; }
    public DateTimeOffset? CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
