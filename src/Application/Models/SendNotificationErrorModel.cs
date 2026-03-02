
namespace Application.Models;

public sealed class SendNotificationErrorModel
    : ISendingIdentityResult, IDeleteSendingIdentityResult, IEmailNotificationResult
{
    public string? Message { get; init; }
    public NotificationErrorCodes? ErrorCode { get; init; }
    public string? CorrelationId { get; init; }
}
