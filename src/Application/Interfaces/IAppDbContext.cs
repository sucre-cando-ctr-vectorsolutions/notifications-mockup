using Application.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.Interfaces;

public interface IAppDbContext
{
    DbSet<NotificationEntity> Notifications { get; }
    DbSet<SendingIdentityEntity> SendingIdentities { get; }
    DbSet<EmailDeliveryEventEntity> EmailDeliveryEvents { get; }
    DbSet<EmailSuppressionEntity> EmailSuppressions { get; }
    DbSet<EmailMessageEntity> EmailMessages { get; }
    DbSet<EmailNotificationEntity> EmailNotifications { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
