using Application.Entities;
using Application.Inputs;
using Application.Models;
using Application.Services;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services;

public class NotificationService : INotificationService
{
    private readonly AppDbContext _db;

    public NotificationService(AppDbContext db) => _db = db;

    public async Task<IEnumerable<NotificationEntity>> GetNotificationsAsync(
        NotificationFilterInput? filter, CancellationToken ct = default)
    {
        var query = _db.Notifications.AsQueryable();

        if (filter is not null)
        {
            if (!string.IsNullOrWhiteSpace(filter.ApplicationId) &&
                Guid.TryParse(filter.ApplicationId, out var appId))
                query = query.Where(n => n.ApplicationId == appId);

            if (!string.IsNullOrWhiteSpace(filter.ExternalTenantId))
                query = query.Where(n => n.ExternalTenantId == filter.ExternalTenantId);

            if (!string.IsNullOrWhiteSpace(filter.Status))
                query = query.Where(n => n.Status == filter.Status);

            query = (filter.OrderBy, filter.OrderDirection) switch
            {
                (NotificationsOrderByFields.CREATED_AT, OrderByDirections.DESC) =>
                    query.OrderByDescending(n => n.CreatedAt),
                (NotificationsOrderByFields.CREATED_AT, _) =>
                    query.OrderBy(n => n.CreatedAt),
                (NotificationsOrderByFields.UPDATED_AT, OrderByDirections.DESC) =>
                    query.OrderByDescending(n => n.UpdatedAt),
                (NotificationsOrderByFields.UPDATED_AT, _) =>
                    query.OrderBy(n => n.UpdatedAt),
                (NotificationsOrderByFields.ID, OrderByDirections.DESC) =>
                    query.OrderByDescending(n => n.NotificationId),
                (NotificationsOrderByFields.ID, _) =>
                    query.OrderBy(n => n.NotificationId),
                _ => query.OrderByDescending(n => n.CreatedAt)
            };

            if (filter.Offset.HasValue)
                query = query.Skip(filter.Offset.Value);

            if (filter.Limit.HasValue)
                query = query.Take(filter.Limit.Value);
        }

        return await query.ToListAsync(ct);
    }

    public async Task<NotificationEntity?> GetByIdAsync(string? id, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(id) || !Guid.TryParse(id, out var guid))
            return null;

        return await _db.Notifications.FindAsync(new object[] { guid }, ct);
    }

    public async Task<string?> DeleteAsync(string notificationId, CancellationToken ct = default)
    {
        if (!Guid.TryParse(notificationId, out var guid))
            return null;

        var entity = await _db.Notifications.FindAsync(new object[] { guid }, ct);
        if (entity is null) return null;

        _db.Notifications.Remove(entity);
        await _db.SaveChangesAsync(ct);
        return notificationId;
    }
}
