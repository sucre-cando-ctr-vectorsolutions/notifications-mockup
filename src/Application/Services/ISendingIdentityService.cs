using Application.Entities;
using Application.Inputs;

namespace Application.Services;

public interface ISendingIdentityService
{
    Task<IEnumerable<SendingIdentityEntity>> GetSendingIdentitiesAsync(
        SendingIdentityFilterInput? filter, CancellationToken ct = default);

    Task<object> CreateAsync(SendingIdentityInput input, CancellationToken ct = default);

    Task<object> UpdateRestrictionsAsync(
        UpdateSendingIdentityRestrictionsInput input, CancellationToken ct = default);

    Task<object> DeleteAsync(string? sendingIdentityId, CancellationToken ct = default);

    Task<object> UpdateOwnershipAsync(
        UpdateSendingIdentityOwnershipInput input, CancellationToken ct = default);
}
