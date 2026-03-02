using Application.Entities;
using Application.Inputs;
using Application.Models;
using Application.Services;
using HotChocolate;
using HotChocolate.Types;

namespace Api.GraphQL;

/// <summary>
/// Resolver implementations for the Mutation type defined in schema.gql.
/// Union-result mutations return marker interfaces (ISendingIdentityResult etc.)
/// so HC can look up the SDL union type name via BindRuntimeType at schema-build time,
/// while the concrete return type is resolved at runtime via BindRuntimeType mappings.
/// </summary>
[ExtendObjectType("Mutation")]
public class MutationResolvers
{
    /// <summary>deleteNotification — @limitVisibility(level:"testing")</summary>
    public async Task<string?> DeleteNotification(
        string notificationId,
        [Service] INotificationService svc,
        CancellationToken cancellationToken)
        => await svc.DeleteAsync(notificationId, cancellationToken);

    /// <summary>Returns SendingIdentity | SendNotificationError</summary>
    public async Task<ISendingIdentityResult?> CreateSendingIdentity(
        SendingIdentityInput input,
        [Service] ISendingIdentityService svc,
        CancellationToken cancellationToken)
        => (ISendingIdentityResult?) await svc.CreateAsync(input, cancellationToken);

    /// <summary>Returns SendingIdentity | SendNotificationError</summary>
    public async Task<ISendingIdentityResult?> UpdateSendingIdentityRestrictions(
        UpdateSendingIdentityRestrictionsInput input,
        [Service] ISendingIdentityService svc,
        CancellationToken cancellationToken)
        => (ISendingIdentityResult?) await svc.UpdateRestrictionsAsync(input, cancellationToken);

    /// <summary>Returns DeleteSendingIdentity | SendNotificationError</summary>
    public async Task<IDeleteSendingIdentityResult?> DeleteSendingIdentity(
        string? sendingIdentityId,
        [Service] ISendingIdentityService svc,
        CancellationToken cancellationToken)
        => (IDeleteSendingIdentityResult?) await svc.DeleteAsync(sendingIdentityId, cancellationToken);

    /// <summary>Returns SendingIdentity | SendNotificationError</summary>
    public async Task<ISendingIdentityResult?> UpdateSendingIdentityOwnership(
        UpdateSendingIdentityOwnershipInput input,
        [Service] ISendingIdentityService svc,
        CancellationToken cancellationToken)
        => (ISendingIdentityResult?) await svc.UpdateOwnershipAsync(input, cancellationToken);

    /// <summary>Returns EmailNotification | SendNotificationError</summary>
    public Task<IEmailNotificationResult?> SendEmailNotification(
        SendEmailNotificationInput input,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(input.SendingIdentityId, out _))
            return Task.FromResult<IEmailNotificationResult?>(new SendNotificationErrorModel
            {
                ErrorCode = NotificationErrorCodes.INVALID_INPUT,
                Message = "sendingIdentityId must be a valid UUID",
                CorrelationId = Guid.NewGuid().ToString()
            });

        if (!Guid.TryParse(input.ApplicationId, out var appId))
            return Task.FromResult<IEmailNotificationResult?>(new SendNotificationErrorModel
            {
                ErrorCode = NotificationErrorCodes.INVALID_INPUT,
                Message = "applicationId must be a valid UUID",
                CorrelationId = Guid.NewGuid().ToString()
            });

        // Stub: in production this would enqueue the email via an email provider.
        var emailNotification = new EmailNotificationEntity
        {
            EmailNotificationId = Guid.NewGuid(),
            NotificationId = Guid.NewGuid(),
            ToAddress = input.ToAddress,
            Subject = input.Subject,
            Status = EmailStatus.SUBMITTED,
            ApplicationId = appId,
            ExternalTenantId = input.ExternalTenantId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        return Task.FromResult<IEmailNotificationResult?>(emailNotification);
    }
}
