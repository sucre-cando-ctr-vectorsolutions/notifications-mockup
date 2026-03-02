using Application.Entities;
using Application.Models;

namespace Application.Services;

public interface IEmailDeliveryEventService
{
    Task<IEnumerable<EmailDeliveryEventEntity>> GetByEmailMessageIdAsync(
        string emailMessageId, CancellationToken ct = default);

    Task<ImportResultDto> ImportCsvAsync(Stream csvStream, CancellationToken ct = default);
}
