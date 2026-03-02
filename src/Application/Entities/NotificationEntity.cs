namespace Application.Entities;

public class NotificationEntity
{
    public Guid NotificationId { get; set; }
    public Guid ApplicationId { get; set; }
    public string? ExternalTenantId { get; set; }
    public string? Subject { get; set; }
    public string? Body { get; set; }
    public Guid? SendingIdentityId { get; set; }
    public string? Status { get; set; }
    public DateTimeOffset? CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
