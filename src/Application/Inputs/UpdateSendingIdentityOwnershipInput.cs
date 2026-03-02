
namespace Application.Inputs;

public sealed class UpdateSendingIdentityOwnershipInput
{
    public string SendingIdentityId { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
}
