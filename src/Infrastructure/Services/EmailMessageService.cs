using Application.Entities;
using Application.Inputs;
using Application.Models;
using Application.Services;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// Implements CX-facing email message queries (AI-1522).
///
/// Design decisions (per solution design):
///   • Year + month parameters required on every call to enable partition pruning.
///   • Tenant ID (externalTenantId) enforced at resolver layer — no cross-tenant queries.
///   • Configurable statement timeout (CxQuery:StatementTimeoutSeconds) applied before
///     every query to protect OLTP latency. Defaults to 30 s.
///   • Page size capped at 100 to prevent unbounded result sets.
/// </summary>
public class EmailMessageService : IEmailMessageService
{
    private readonly AppDbContext _db;
    private readonly ILogger<EmailMessageService> _logger;
    private readonly int _statementTimeoutSeconds;

    public EmailMessageService(
        AppDbContext db,
        ILogger<EmailMessageService> logger,
        IConfiguration config)
    {
        _db = db;
        _logger = logger;
        _statementTimeoutSeconds = int.TryParse(config["CxQuery:StatementTimeoutSeconds"], out var t) ? t : 30;
    }

    public async Task<SearchEmailMessagesResult> SearchAsync(
        SearchEmailMessagesInput input, CancellationToken ct = default)
    {
        if (!Guid.TryParse(input.ApplicationId, out var appId))
            return EmptyResult(input);

        ApplyStatementTimeout();

        var query = _db.EmailMessages
            .Where(m => m.ApplicationId == appId)
            .Where(m => m.ExternalTenantId == input.ExternalTenantId)
            // Partition pruning: filter on created_at year/month so the DB can skip irrelevant partitions
            .Where(m => m.CreatedAt.HasValue
                && m.CreatedAt.Value.Year  == input.Year
                && m.CreatedAt.Value.Month == input.Month);

        if (input.DateFrom.HasValue)
            query = query.Where(m => m.CreatedAt >= input.DateFrom.Value.ToUniversalTime());

        if (input.DateTo.HasValue)
            query = query.Where(m => m.CreatedAt <= input.DateTo.Value.ToUniversalTime());

        if (input.Recipients.Count > 0)
            query = query.Where(m => m.ToAddress != null && input.Recipients.Contains(m.ToAddress));

        if (input.Statuses is { Count: > 0 })
            query = query.Where(m => m.Status.HasValue && input.Statuses.Contains(m.Status.Value));

        if (!string.IsNullOrEmpty(input.Sender))
            query = query.Where(m => m.FromAddress == input.Sender);

        var page     = Math.Max(1, input.Page ?? 1);
        var pageSize = Math.Clamp(input.PageSize ?? 100, 1, 100);

        // Fetch one extra row to determine hasNextPage without a separate COUNT query
        var rows = await query
            .OrderByDescending(m => m.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1)
            .ToListAsync(ct);

        var hasNextPage = rows.Count > pageSize;
        if (hasNextPage)
            rows = rows.Take(pageSize).ToList();

        return new SearchEmailMessagesResult
        {
            EmailMessages = rows,
            Pagination    = new SearchPageInfo
            {
                Page        = page,
                PageSize    = pageSize,
                HasNextPage = hasNextPage
            }
        };
    }

    public async Task<EmailMessageTimelineResult?> GetTimelineAsync(
        EmailMessageTimelineInput input, CancellationToken ct = default)
    {
        if (!Guid.TryParse(input.EmailMessageId, out var messageId))
            return null;

        ApplyStatementTimeout();

        // Include year/month predicate so the planner can use partition pruning
        var message = await _db.EmailMessages
            .Where(m => m.EmailMessageId == messageId
                && m.CreatedAt.HasValue
                && m.CreatedAt.Value.Year  == input.Year
                && m.CreatedAt.Value.Month == input.Month)
            .FirstOrDefaultAsync(ct);

        if (message is null)
        {
            _logger.LogWarning(
                "emailMessageTimeline: message {Id} not found for {Year}-{Month:D2}",
                messageId, input.Year, input.Month);
            return null;
        }

        var events = await _db.EmailDeliveryEvents
            .Where(e => e.EmailMessageId == messageId)
            .OrderBy(e => e.EventTime)
            .ToListAsync(ct);

        return new EmailMessageTimelineResult
        {
            EmailMessage = message,
            Events       = events
        };
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void ApplyStatementTimeout()
        => _db.Database.SetCommandTimeout(TimeSpan.FromSeconds(_statementTimeoutSeconds));

    private static SearchEmailMessagesResult EmptyResult(SearchEmailMessagesInput input) =>
        new()
        {
            EmailMessages = Enumerable.Empty<EmailMessageEntity>(),
            Pagination    = new SearchPageInfo { Page = input.Page ?? 1, PageSize = input.PageSize ?? 100 }
        };
}
