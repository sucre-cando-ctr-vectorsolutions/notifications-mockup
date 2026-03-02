using Application.Entities;
using Application.Inputs;

namespace Application.Services;

public interface INotificationService
{
    Task<IEnumerable<NotificationEntity>> GetNotificationsAsync(
        NotificationFilterInput? filter, CancellationToken ct = default);

    Task<NotificationEntity?> GetByIdAsync(string? id, CancellationToken ct = default);

    Task<string?> DeleteAsync(string notificationId, CancellationToken ct = default);
}
