using Application.Entities;

namespace Application.Models;

public class SearchEmailMessagesResult
{
    public IEnumerable<EmailMessageEntity> EmailMessages { get; set; } = Enumerable.Empty<EmailMessageEntity>();
    public SearchPageInfo Pagination { get; set; } = new();
}
