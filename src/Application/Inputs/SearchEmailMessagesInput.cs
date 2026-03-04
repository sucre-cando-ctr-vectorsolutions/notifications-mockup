using Application.Models;

namespace Application.Inputs;

public class SearchEmailMessagesInput
{
    public string ApplicationId { get; set; } = "";
    public string ExternalTenantId { get; set; } = "";
    public int Year { get; set; }
    public int Month { get; set; }
    public DateTimeOffset? DateFrom { get; set; }
    public DateTimeOffset? DateTo { get; set; }
    public List<string> Recipients { get; set; } = new();
    public List<EmailStatus>? Statuses { get; set; }
    public string? Sender { get; set; }
    public int? Page { get; set; }
    public int? PageSize { get; set; }
}
