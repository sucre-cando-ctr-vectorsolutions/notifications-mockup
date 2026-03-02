
using Application.Models;

namespace Application.Inputs;

public sealed class SendingIdentityFilterInput
{
    public string? ApplicationId { get; set; }
    public string? ExternalTenantId { get; set; }
    public SendingIdentityType? Type { get; set; }
    public VerificationStatus? VerificationStatus { get; set; }
}
