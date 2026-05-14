using System.ComponentModel.DataAnnotations;
using DataIngestionService.Contracts;
using DataIngestionService.Services;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;

namespace DataIngestionService.Controllers;

[ApiController]
[Route("ingest")]
public sealed class IngestController(IBatchIngestionService batchIngestion, ISingleTransactionIngestionService singleIngestion) : ControllerBase
{
    /// <summary>CSV upload (~100K+ rows). Streaming read and batched insert.</summary>
    [HttpPost("batch")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(120 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 120 * 1024 * 1024)]
    [ProducesResponseType(typeof(BatchIngestResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<BatchIngestResponse>> Batch([Required] IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length == 0)
            return BadRequest(Problem("CSV file is required.", StatusCodes.Status400BadRequest));

        await using var stream = file.OpenReadStream();
        var result = await batchIngestion.IngestCsvAsync(stream, cancellationToken);
        return Ok(result);
    }

    /// <summary>Single transaction JSON. Duplicate fingerprint returns 409 Conflict.</summary>
    [HttpPost("transaction")]
    [ProducesResponseType(typeof(SingleTransactionIngestResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(SingleTransactionIngestResponse), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SingleTransactionIngestResponse>> Transaction(
        [FromBody] TransactionIngestRequest request,
        CancellationToken cancellationToken)
    {
        var result = await singleIngestion.IngestAsync(request, cancellationToken);
        if (result.IsDuplicate)
            return Conflict(result);

        return CreatedAtAction(
            "GetCustomerTransactions",
            "Customers",
            new { id = request.CustomerId.Trim() },
            result);
    }

    private static ProblemDetails Problem(string title, int status) =>
        new() { Title = title, Status = status };
}
