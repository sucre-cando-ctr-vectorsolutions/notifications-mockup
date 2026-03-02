
using Application.Models;

namespace Application.Inputs;

public sealed class SendingIdentityInput
{
    public string ApplicationId { get; set; } = string.Empty;
    public string? ExternalTenantId { get; set; }
    public SendingIdentityType Type { get; set; }
    public string Address { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? OwnerId { get; set; }
}
