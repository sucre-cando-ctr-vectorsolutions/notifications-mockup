using System.Globalization;
using Application.Entities;
using Application.Models;
using Application.Services;
using CsvHelper;
using CsvHelper.Configuration;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Services;

public class EmailDeliveryEventService : IEmailDeliveryEventService
{
    private readonly AppDbContext _db;

    public EmailDeliveryEventService(AppDbContext db) => _db = db;

    public async Task<IEnumerable<EmailDeliveryEventEntity>> GetByEmailMessageIdAsync(
        string emailMessageId, CancellationToken ct = default)
    {
        if (!Guid.TryParse(emailMessageId, out var guid))
            return Enumerable.Empty<EmailDeliveryEventEntity>();

        return await _db.EmailDeliveryEvents
            .Where(e => e.EmailMessageId == guid)
            .ToListAsync(ct);
    }

    public async Task<ImportResultDto> ImportCsvAsync(Stream csvStream, CancellationToken ct = default)
    {
        const int batchSize = 1_000;

        var result = new ImportResultDto();
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            MissingFieldFound = null,
            BadDataFound = null,
            TrimOptions = TrimOptions.Trim
        };

        using var reader = new StreamReader(csvStream, leaveOpen: true);
        using var csv = new CsvReader(reader, config);
        csv.Context.RegisterClassMap<EmailDeliveryEventCsvMap>();

        await csv.ReadAsync();
        csv.ReadHeader();

        int rowNum = 1;
        var batch = new List<(int Row, EmailDeliveryEventEntity Entity)>(batchSize);

        while (await csv.ReadAsync())
        {
            rowNum++;
            try
            {
                var row = csv.GetRecord<EmailDeliveryEventCsvRow>()!;
                batch.Add((rowNum, MapRowToEntity(row)));
            }
            catch (Exception ex)
            {
                result.Failed++;
                result.Errors.Add(new ImportRowError { Row = rowNum, Message = ex.Message });
            }

            if (batch.Count >= batchSize)
            {
                await FlushBatchAsync(batch, result, ct);
                batch.Clear();
            }
        }

        if (batch.Count > 0)
            await FlushBatchAsync(batch, result, ct);

        return result;
    }

    private async Task FlushBatchAsync(
        List<(int Row, EmailDeliveryEventEntity Entity)> batch,
        ImportResultDto result,
        CancellationToken ct)
    {
        var ids = batch.Select(b => b.Entity.EmailDeliveryEventId).ToList();
        var existingIds = (await _db.EmailDeliveryEvents
            .Where(e => ids.Contains(e.EmailDeliveryEventId))
            .Select(e => e.EmailDeliveryEventId)
            .ToListAsync(ct))
            .ToHashSet();

        int willInsert = 0, willUpdate = 0;
        foreach (var (_, entity) in batch)
        {
            if (existingIds.Contains(entity.EmailDeliveryEventId))
            {
                // Attach the incoming entity directly and mark it fully modified —
                // avoids a round-trip to load the tracked entity's current values.
                _db.Entry(entity).State = EntityState.Modified;
                willUpdate++;
            }
            else
            {
                _db.EmailDeliveryEvents.Add(entity);
                willInsert++;
            }
        }

        try
        {
            await _db.SaveChangesAsync(ct);
            result.Inserted += willInsert;
            result.Updated  += willUpdate;
        }
        catch (Exception ex)
        {
            result.Failed += batch.Count;
            foreach (var (row, _) in batch)
                result.Errors.Add(new ImportRowError { Row = row, Message = ex.Message });
        }
        finally
        {
            // Must clear between batches so the next batch doesn't see stale tracked entities.
            _db.ChangeTracker.Clear();
        }
    }

    // ── Mapping helpers ───────────────────────────────────────────────────────

    private static EmailDeliveryEventEntity MapRowToEntity(EmailDeliveryEventCsvRow row)
    {
        if (!Guid.TryParse(row.EmailDeliveryEventId, out var eventId))
            throw new FormatException($"Invalid email_delivery_event_id: '{row.EmailDeliveryEventId}'");

        if (!Guid.TryParse(row.ApplicationId, out var appId))
            throw new FormatException($"Invalid application_id: '{row.ApplicationId}'");

        var (eventType, eventTypeRaw) = ParseEventType(row.EventType);

        return new EmailDeliveryEventEntity
        {
            EmailDeliveryEventId = eventId,
            EmailMessageId       = TryParseGuid(row.EmailMessageId),
            EventTime            = ParseEventTime(row.EventTime2),
            EventType            = eventType,
            EventTypeRaw         = eventTypeRaw,
            BounceType           = NullIfEmpty(row.BounceType),
            BounceSubType        = NullIfEmpty(row.BounceSubType),
            BounceStatusCode     = NullIfEmpty(row.BounceStatusCode),
            BounceDiagnosticCode = NullIfEmpty(row.BounceDiagnosticCode),
            ComplaintType        = NullIfEmpty(row.ComplaintType),
            DelayType            = NullIfEmpty(row.DelayType),
            ErrorCode            = NullIfEmpty(row.ErrorCode),
            ApplicationId        = appId,
            ExternalTenantId     = NullIfEmpty(row.ExternalTenantId),
            CreateDatetime       = ParseCreateDatetime(row.CreateDatetime)
        };
    }

    /// <summary>
    /// Parses event_type: accepts enum name (case-insensitive) or integer ordinal 0..8.
    /// Out-of-range integers map to ERROR; raw value stored for troubleshooting.
    /// </summary>
    private static (EmailStatus? status, string? raw) ParseEventType(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return (null, null);

        if (Enum.TryParse<EmailStatus>(raw, ignoreCase: true, out var byName))
            return (byName, null);

        if (int.TryParse(raw, out var ordinal))
        {
            var status = ordinal >= 0 && ordinal <= 8
                ? (EmailStatus)ordinal
                : EmailStatus.ERROR;
            return (status, raw);
        }

        return (EmailStatus.ERROR, raw);
    }

    /// <summary>
    /// Parses event_time (no timezone) — treated as UTC.
    /// </summary>
    private static DateTimeOffset? ParseEventTime(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;

        string[] formats =
        {
            "yyyy-MM-dd HH:mm:ss.fff",
            "yyyy-MM-dd HH:mm:ss.ff",
            "yyyy-MM-dd HH:mm:ss.f",
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-dd"
        };

        if (DateTime.TryParseExact(raw.Trim(), formats,
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return new DateTimeOffset(dt, TimeSpan.Zero);

        return null;
    }

    /// <summary>
    /// Parses create_datetime which includes timezone offset.
    /// </summary>
    private static DateTimeOffset? ParseCreateDatetime(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;

        string[] formats =
        {
            "yyyy-MM-dd HH:mm:ss.fff zzz",
            "yyyy-MM-dd HH:mm:ss.ff zzz",
            "yyyy-MM-dd HH:mm:ss.f zzz",
            "yyyy-MM-dd HH:mm:ss zzz",
            "yyyy-MM-dd HH:mm:ss.fffzzz",
            "yyyy-MM-dd HH:mm:ss.ffzzz",
        };

        if (DateTimeOffset.TryParseExact(raw.Trim(), formats,
            CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var dto))
            return dto.ToUniversalTime();

        if (DateTimeOffset.TryParse(raw.Trim(), out var dto2))
            return dto2.ToUniversalTime();

        return null;
    }

    private static Guid? TryParseGuid(string? raw) =>
        !string.IsNullOrWhiteSpace(raw) && Guid.TryParse(raw, out var g) ? g : null;

    private static string? NullIfEmpty(string? raw) =>
        string.IsNullOrWhiteSpace(raw) ? null : raw.Trim();
}

// ── CSV DTO & ClassMap ─────────────────────────────────────────────────────────

public sealed class EmailDeliveryEventCsvRow
{
    public string? EmailDeliveryEventId { get; set; }
    public string? EmailMessageId { get; set; }
    public string? EventTime2 { get; set; }    // maps to "event_time" column
    public string? EventType { get; set; }
    public string? BounceType { get; set; }
    public string? BounceSubType { get; set; }
    public string? BounceStatusCode { get; set; }
    public string? BounceDiagnosticCode { get; set; }
    public string? ComplaintType { get; set; }
    public string? DelayType { get; set; }
    public string? ErrorCode { get; set; }
    public string? ApplicationId { get; set; }
    public string? ExternalTenantId { get; set; }
    public string? CreateDatetime { get; set; }
}

public sealed class EmailDeliveryEventCsvMap : ClassMap<EmailDeliveryEventCsvRow>
{
    public EmailDeliveryEventCsvMap()
    {
        Map(m => m.EmailDeliveryEventId).Name("email_delivery_event_id");
        Map(m => m.EmailMessageId).Name("email_message_id");
        Map(m => m.EventTime2).Name("event_time");
        Map(m => m.EventType).Name("event_type");
        Map(m => m.BounceType).Name("bounce_type");
        Map(m => m.BounceSubType).Name("bounce_sub_type");
        Map(m => m.BounceStatusCode).Name("bounce_status_code");
        Map(m => m.BounceDiagnosticCode).Name("bounce_diagnostic_code");
        Map(m => m.ComplaintType).Name("complaint_type");
        Map(m => m.DelayType).Name("delay_type");
        Map(m => m.ErrorCode).Name("error_code");
        Map(m => m.ApplicationId).Name("application_id");
        Map(m => m.ExternalTenantId).Name("external_tenant_id");
        Map(m => m.CreateDatetime).Name("create_datetime");
    }
}
