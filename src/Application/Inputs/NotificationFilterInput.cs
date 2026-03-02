
using Application.Models;

namespace Application.Inputs;

public sealed class NotificationFilterInput
{
    public string? ApplicationId { get; set; }
    public string? ExternalTenantId { get; set; }
    public string? Status { get; set; }
    public NotificationsOrderByFields? OrderBy { get; set; }
    public OrderByDirections? OrderDirection { get; set; }
    public int? Limit { get; set; }
    public int? Offset { get; set; }
}
