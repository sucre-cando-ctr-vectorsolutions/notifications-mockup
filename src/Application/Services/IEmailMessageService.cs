using Application.Inputs;
using Application.Models;

namespace Application.Services;

public interface IEmailMessageService
{
    Task<SearchEmailMessagesResult> SearchAsync(SearchEmailMessagesInput input, CancellationToken ct = default);
    Task<EmailMessageTimelineResult?> GetTimelineAsync(EmailMessageTimelineInput input, CancellationToken ct = default);
}
