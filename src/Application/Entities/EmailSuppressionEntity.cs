using Application.Models;

namespace Application.Entities;

public class EmailSuppressionEntity
{
    public Guid EmailSuppressionId { get; set; }
    public string EmailAddress { get; set; } = string.Empty;
    public EmailSuppressionReason? Reason { get; set; }
    public Guid ApplicationId { get; set; }
    public string? ExternalTenantId { get; set; }
    public DateTimeOffset? CreatedAt { get; set; }
}
