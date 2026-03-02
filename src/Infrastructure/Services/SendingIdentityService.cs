using Application.Entities;
using Application.Inputs;
using Application.Models;
using Application.Services;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services;

public class SendingIdentityService : ISendingIdentityService
{
    private readonly AppDbContext _db;

    public SendingIdentityService(AppDbContext db) => _db = db;

    public async Task<IEnumerable<SendingIdentityEntity>> GetSendingIdentitiesAsync(
        SendingIdentityFilterInput? filter, CancellationToken ct = default)
    {
        var query = _db.SendingIdentities.AsQueryable();

        if (filter is not null)
        {
            if (!string.IsNullOrWhiteSpace(filter.ApplicationId) &&
                Guid.TryParse(filter.ApplicationId, out var appId))
                query = query.Where(s => s.ApplicationId == appId);

            if (!string.IsNullOrWhiteSpace(filter.ExternalTenantId))
                query = query.Where(s => s.ExternalTenantId == filter.ExternalTenantId);

            if (filter.Type.HasValue)
                query = query.Where(s => s.Type == filter.Type.Value);

            if (filter.VerificationStatus.HasValue)
                query = query.Where(s => s.VerificationStatus == filter.VerificationStatus.Value);
        }

        return await query.ToListAsync(ct);
    }

    public async Task<object> CreateAsync(SendingIdentityInput input, CancellationToken ct = default)
    {
        if (!Guid.TryParse(input.ApplicationId, out var appId))
            return Error("INVALID_INPUT", "applicationId must be a valid UUID");

        var entity = new SendingIdentityEntity
        {
            SendingIdentityId = Guid.NewGuid(),
            ApplicationId = appId,
            ExternalTenantId = input.ExternalTenantId,
            Type = input.Type,
            Address = input.Address,
            DisplayName = input.DisplayName,
            OwnerId = input.OwnerId,
            VerificationStatus = VerificationStatus.PENDING,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _db.SendingIdentities.Add(entity);
        await _db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task<object> UpdateRestrictionsAsync(
        UpdateSendingIdentityRestrictionsInput input, CancellationToken ct = default)
    {
        if (!Guid.TryParse(input.SendingIdentityId, out var guid))
            return Error("INVALID_INPUT", "sendingIdentityId must be a valid UUID");

        var entity = await _db.SendingIdentities.FindAsync(new object[] { guid }, ct);
        if (entity is null)
            return Error("NOT_FOUND", $"SendingIdentity {input.SendingIdentityId} not found");

        entity.RestrictionType = input.RestrictionType;
        entity.Allowlist = input.Allowlist?.ToArray();
        entity.Blocklist = input.Blocklist?.ToArray();
        entity.UpdatedAt = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(ct);
        return entity;
    }

    public async Task<object> DeleteAsync(string? sendingIdentityId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(sendingIdentityId) ||
            !Guid.TryParse(sendingIdentityId, out var guid))
            return Error("INVALID_INPUT", "sendingIdentityId must be a valid UUID");

        var entity = await _db.SendingIdentities.FindAsync(new object[] { guid }, ct);
        if (entity is null)
            return Error("NOT_FOUND", $"SendingIdentity {sendingIdentityId} not found");

        _db.SendingIdentities.Remove(entity);
        await _db.SaveChangesAsync(ct);

        return new DeleteSendingIdentityModel
        {
            SendingIdentityId = sendingIdentityId,
            Deleted = true
        };
    }

    public async Task<object> UpdateOwnershipAsync(
        UpdateSendingIdentityOwnershipInput input, CancellationToken ct = default)
    {
        if (!Guid.TryParse(input.SendingIdentityId, out var guid))
            return Error("INVALID_INPUT", "sendingIdentityId must be a valid UUID");

        var entity = await _db.SendingIdentities.FindAsync(new object[] { guid }, ct);
        if (entity is null)
            return Error("NOT_FOUND", $"SendingIdentity {input.SendingIdentityId} not found");

        entity.OwnerId = input.OwnerId;
        entity.UpdatedAt = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(ct);
        return entity;
    }

    private static SendNotificationErrorModel Error(string code, string message) =>
        new()
        {
            ErrorCode = Enum.TryParse<NotificationErrorCodes>(code, out var ec)
                ? ec : NotificationErrorCodes.UNKNOWN,
            Message = message,
            CorrelationId = Guid.NewGuid().ToString()
        };
}
