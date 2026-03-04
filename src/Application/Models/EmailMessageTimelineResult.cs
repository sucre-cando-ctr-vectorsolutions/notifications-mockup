using Application.Entities;

namespace Application.Models;

public class EmailMessageTimelineResult
{
    public EmailMessageEntity EmailMessage { get; set; } = null!;
    public IEnumerable<EmailDeliveryEventEntity> Events { get; set; } = Enumerable.Empty<EmailDeliveryEventEntity>();
}
