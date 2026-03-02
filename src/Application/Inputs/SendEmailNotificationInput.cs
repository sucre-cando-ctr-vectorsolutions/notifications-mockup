
namespace Application.Inputs;

public sealed class SendEmailNotificationInput
{
    public string ApplicationId { get; set; } = string.Empty;
    public string? ExternalTenantId { get; set; }
    public string SendingIdentityId { get; set; } = string.Empty;
    public string ToAddress { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
}
