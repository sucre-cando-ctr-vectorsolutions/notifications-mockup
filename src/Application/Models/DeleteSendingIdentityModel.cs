
namespace Application.Models;

public sealed class DeleteSendingIdentityModel : IDeleteSendingIdentityResult
{
    public required string SendingIdentityId { get; init; }
    public bool Deleted { get; init; }
}
