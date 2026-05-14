using DataIngestionService.Contracts;
using DataIngestionService.Services;
using Microsoft.AspNetCore.Mvc;

namespace DataIngestionService.Controllers;

[ApiController]
[Route("customers")]
public sealed class CustomersController(ICustomerTransactionsQuery query) : ControllerBase
{
    [HttpGet("{id}/transactions", Name = "GetCustomerTransactions")]
    [ProducesResponseType(typeof(PagedResult<TransactionQueryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<TransactionQueryDto>>> GetTransactions(
        string id,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] DateTimeOffset? from = null,
        [FromQuery] DateTimeOffset? to = null,
        [FromQuery] string? currency = null,
        [FromQuery] string? sourceChannel = null,
        [FromQuery] decimal? minAmount = null,
        [FromQuery] decimal? maxAmount = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id))
            return BadRequest(Problem("Customer id is required.", StatusCodes.Status400BadRequest));

        if (page < 1)
            return BadRequest(Problem("page must be >= 1", StatusCodes.Status400BadRequest));
        if (pageSize is < 1 or > 200)
            return BadRequest(Problem("pageSize must be between 1 and 200", StatusCodes.Status400BadRequest));

        var filter = new TransactionListFilter
        {
            From = from,
            To = to,
            Currency = currency,
            SourceChannel = sourceChannel,
            MinAmount = minAmount,
            MaxAmount = maxAmount
        };

        var result = await query.ListAsync(id, page, pageSize, filter, cancellationToken);
        return Ok(result);
    }

    private static ProblemDetails Problem(string title, int status) =>
        new() { Title = title, Status = status };
}
