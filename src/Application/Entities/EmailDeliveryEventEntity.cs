using Application.Models;

namespace Application.Entities;

public class EmailDeliveryEventEntity
{
    public Guid EmailDeliveryEventId { get; set; }
    public Guid? EmailMessageId { get; set; }

    /// <summary>event_time from CSV/schema — stored as timestamptz, assumed UTC when no offset present.</summary>
    public DateTimeOffset? EventTime { get; set; }

    /// <summary>Parsed EmailStatus enum value.</summary>
    public EmailStatus? EventType { get; set; }

    /// <summary>Raw CSV value for event_type — stored only in DB for troubleshooting (not in GraphQL schema).</summary>
    public string? EventTypeRaw { get; set; }

    public string? BounceType { get; set; }
    public string? BounceSubType { get; set; }
    public string? BounceStatusCode { get; set; }
    public string? BounceDiagnosticCode { get; set; }
    public string? ComplaintType { get; set; }
    public string? DelayType { get; set; }
    public string? ErrorCode { get; set; }
    public Guid ApplicationId { get; set; }
    public string? ExternalTenantId { get; set; }

    /// <summary>create_datetime from CSV — audit field, stored in DB only (not exposed in GraphQL).</summary>
    public DateTimeOffset? CreateDatetime { get; set; }
}
