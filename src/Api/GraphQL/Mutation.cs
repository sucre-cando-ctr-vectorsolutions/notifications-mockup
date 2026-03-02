using Application.Entities;
using Application.Inputs;
using Application.Models;
using Application.Services;
using HotChocolate;
using HotChocolate.Types;

namespace Api.GraphQL;

/// <summary>
/// Resolver implementations for the Mutation type defined in schema.gql.
///
/// Uses ObjectTypeExtension (descriptor API) instead of [ExtendObjectType] annotations
/// so HC binds resolvers to SDL fields explicitly by name — no return-type inference
/// required. This is the correct pattern for SDL-first union return types, where HC
/// would otherwise fail to match an `object?`-returning method to the SDL union field.
/// </summary>
public class MutationResolvers : ObjectTypeExtension
{
    protected override void Configure(IObjectTypeDescriptor descriptor)
    {
        descriptor.Name("Mutation");

        // deleteNotification — @limitVisibility(level:"testing")
        descriptor.Field("deleteNotification")
            .Resolve(async ctx =>
            {
                var svc = ctx.Service<INotificationService>();
                var id  = ctx.ArgumentValue<string>("notificationId");
                return await svc.DeleteAsync(id, ctx.RequestAborted);
            });

        // createSendingIdentity → SendingIdentity | SendNotificationError
        descriptor.Field("createSendingIdentity")
            .Resolve(async ctx =>
            {
                var svc   = ctx.Service<ISendingIdentityService>();
                var input = ctx.ArgumentValue<SendingIdentityInput>("input");
                return await svc.CreateAsync(input, ctx.RequestAborted);
            });

        // updateSendingIdentityRestrictions → SendingIdentity | SendNotificationError
        descriptor.Field("updateSendingIdentityRestrictions")
            .Resolve(async ctx =>
            {
                var svc   = ctx.Service<ISendingIdentityService>();
                var input = ctx.ArgumentValue<UpdateSendingIdentityRestrictionsInput>("input");
                return await svc.UpdateRestrictionsAsync(input, ctx.RequestAborted);
            });

        // deleteSendingIdentity → DeleteSendingIdentity | SendNotificationError
        descriptor.Field("deleteSendingIdentity")
            .Resolve(async ctx =>
            {
                var svc = ctx.Service<ISendingIdentityService>();
                var id  = ctx.ArgumentValue<string?>("sendingIdentityId");
                return await svc.DeleteAsync(id, ctx.RequestAborted);
            });

        // updateSendingIdentityOwnership → SendingIdentity | SendNotificationError
        descriptor.Field("updateSendingIdentityOwnership")
            .Resolve(async ctx =>
            {
                var svc   = ctx.Service<ISendingIdentityService>();
                var input = ctx.ArgumentValue<UpdateSendingIdentityOwnershipInput>("input");
                return await svc.UpdateOwnershipAsync(input, ctx.RequestAborted);
            });

        // sendEmailNotification → EmailNotification | SendNotificationError
        descriptor.Field("sendEmailNotification")
            .Resolve(ctx =>
            {
                var input = ctx.ArgumentValue<SendEmailNotificationInput>("input");

                if (!Guid.TryParse(input.SendingIdentityId, out _))
                    return (object?)new SendNotificationErrorModel
                    {
                        ErrorCode    = NotificationErrorCodes.INVALID_INPUT,
                        Message      = "sendingIdentityId must be a valid UUID",
                        CorrelationId = Guid.NewGuid().ToString()
                    };

                if (!Guid.TryParse(input.ApplicationId, out var appId))
                    return (object?)new SendNotificationErrorModel
                    {
                        ErrorCode    = NotificationErrorCodes.INVALID_INPUT,
                        Message      = "applicationId must be a valid UUID",
                        CorrelationId = Guid.NewGuid().ToString()
                    };

                // Stub: in production this would enqueue the email via an email provider.
                return (object?)new EmailNotificationEntity
                {
                    EmailNotificationId = Guid.NewGuid(),
                    NotificationId      = Guid.NewGuid(),
                    ToAddress           = input.ToAddress,
                    Subject             = input.Subject,
                    Status              = EmailStatus.SUBMITTED,
                    ApplicationId       = appId,
                    ExternalTenantId    = input.ExternalTenantId,
                    CreatedAt           = DateTimeOffset.UtcNow,
                    UpdatedAt           = DateTimeOffset.UtcNow
                };
            });
    }
}
