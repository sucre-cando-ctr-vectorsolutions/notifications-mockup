
namespace Application.Models;

public sealed class ImportResultDto
{
    public int Inserted { get; set; }
    public int Updated { get; set; }
    public int Failed { get; set; }
    public List<ImportRowError> Errors { get; set; } = new();
}

public sealed class ImportRowError
{
    public int Row { get; init; }
    public string Message { get; init; } = string.Empty;
}
