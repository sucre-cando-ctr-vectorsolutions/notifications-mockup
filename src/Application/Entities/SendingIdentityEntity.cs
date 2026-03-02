using Application.Models;

namespace Application.Entities;

public class SendingIdentityEntity : ISendingIdentityResult
{
    public Guid SendingIdentityId { get; set; }
    public Guid ApplicationId { get; set; }
    public string? ExternalTenantId { get; set; }
    public SendingIdentityType? Type { get; set; }
    public string? Address { get; set; }
    public string? DisplayName { get; set; }
    public VerificationStatus? VerificationStatus { get; set; }
    public SendingIdentityRestrictionType? RestrictionType { get; set; }
    public string[]? Allowlist { get; set; }
    public string[]? Blocklist { get; set; }
    public string? OwnerId { get; set; }
    public DateTimeOffset? CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
