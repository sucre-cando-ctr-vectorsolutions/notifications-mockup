using Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/import")]
public class ImportController : ControllerBase
{
    private readonly IEmailDeliveryEventService _svc;
    private readonly ILogger<ImportController> _logger;

    public ImportController(IEmailDeliveryEventService svc, ILogger<ImportController> logger)
    {
        _svc = svc;
        _logger = logger;
    }

    /// <summary>
    /// POST /api/import/email-delivery-events
    /// Content-Type: multipart/form-data
    /// Field name: "file"
    ///
    /// Parses the uploaded CSV and upserts rows into email_delivery_events.
    /// Returns: { inserted, updated, failed, errors: [{row, message}] }
    ///
    /// Auth: x-vtp-principal header required (enforced by ApiKeyMiddleware).
    /// </summary>
    [HttpPost("email-delivery-events")]
    [RequestSizeLimit(2L * 1024 * 1024 * 1024)]          // 2 GB — Kestrel body limit
    [RequestFormLimits(MultipartBodyLengthLimit = 2L * 1024 * 1024 * 1024)] // 2 GB — form reader limit
    public async Task<IActionResult> ImportEmailDeliveryEvents(
        IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { error = "No file uploaded or file is empty." });

        var extension = System.IO.Path.GetExtension(file.FileName);
        if (!string.IsNullOrEmpty(extension) &&
            !extension.Equals(".csv", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { error = "Only .csv files are accepted." });

        _logger.LogInformation("Starting CSV import: {FileName} ({Bytes} bytes)",
            file.FileName, file.Length);

        await using var stream = file.OpenReadStream();

        try
        {
            var result = await _svc.ImportCsvAsync(stream, cancellationToken);

            _logger.LogInformation(
                "CSV import complete — inserted:{Ins} updated:{Upd} failed:{Fail}",
                result.Inserted, result.Updated, result.Failed);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CSV import failed");
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { error = "Import failed: " + ex.Message });
        }
    }
}
