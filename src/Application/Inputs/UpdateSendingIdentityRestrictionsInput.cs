
using Application.Models;

namespace Application.Inputs;

public sealed class UpdateSendingIdentityRestrictionsInput
{
    public string SendingIdentityId { get; set; } = string.Empty;
    public SendingIdentityRestrictionType RestrictionType { get; set; }
    public List<string>? Allowlist { get; set; }
    public List<string>? Blocklist { get; set; }
}
