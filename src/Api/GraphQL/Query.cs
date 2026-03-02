using Application.Entities;
using Application.Inputs;
using Application.Services;
using HotChocolate;
using HotChocolate.Types;

namespace Api.GraphQL;

/// <summary>
/// Resolver implementations for the Query type defined in schema.gql.
/// Method names match SDL field names (HotChocolate applies camelCase convention).
/// </summary>
[ExtendObjectType("Query")]
public class QueryResolvers
{
    public async Task<IEnumerable<NotificationEntity>?> Notifications(
        NotificationFilterInput? filter,
        [Service] INotificationService svc,
        CancellationToken cancellationToken)
        => await svc.GetNotificationsAsync(filter, cancellationToken);

    public async Task<NotificationEntity?> Notification(
        string? id,
        [Service] INotificationService svc,
        CancellationToken cancellationToken)
        => await svc.GetByIdAsync(id, cancellationToken);

    public async Task<IEnumerable<SendingIdentityEntity>?> SendingIdentities(
        SendingIdentityFilterInput? filter,
        [Service] ISendingIdentityService svc,
        CancellationToken cancellationToken)
        => await svc.GetSendingIdentitiesAsync(filter, cancellationToken);

    public async Task<IEnumerable<EmailDeliveryEventEntity>?> EmailDeliveryEvents(
        string emailMessageId,
        [Service] IEmailDeliveryEventService svc,
        CancellationToken cancellationToken)
        => await svc.GetByEmailMessageIdAsync(emailMessageId, cancellationToken);
}
