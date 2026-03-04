using Application.Entities;
using Application.Inputs;
using Application.Models;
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

    public async Task<SearchEmailMessagesResult> SearchEmailMessages(
        SearchEmailMessagesInput input,
        [Service] IEmailMessageService svc,
        CancellationToken cancellationToken)
        => await svc.SearchAsync(input, cancellationToken);

    public async Task<EmailMessageTimelineResult> EmailMessageTimeline(
        EmailMessageTimelineInput input,
        [Service] IEmailMessageService svc,
        CancellationToken cancellationToken)
    {
        var result = await svc.GetTimelineAsync(input, cancellationToken);
        if (result is null)
            throw new GraphQLException(
                ErrorBuilder.New()
                    .SetMessage($"Email message '{input.EmailMessageId}' not found for {input.Year}-{input.Month:D2}.")
                    .SetCode("EMAIL_MESSAGE_NOT_FOUND")
                    .Build());
        return result;
    }
}
