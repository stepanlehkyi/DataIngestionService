using DataIngestionService.Contracts;
using DataIngestionService.Services;
using Microsoft.AspNetCore.Mvc;

namespace DataIngestionService.Controllers;

[ApiController]
[Route("stats")]
public sealed class StatsController(IStatsQueryService stats) : ControllerBase
{
    [HttpGet("summary")]
    [ProducesResponseType(typeof(StatsSummaryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<StatsSummaryResponse>> Summary(CancellationToken cancellationToken)
    {
        var result = await stats.GetSummaryAsync(cancellationToken);
        return Ok(result);
    }
}
