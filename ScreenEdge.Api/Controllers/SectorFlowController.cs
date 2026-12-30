using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ScreenEdge.Api.Services;

namespace ScreenEdge.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/sector-flow")]
public sealed class SectorFlowController(
    NsdlSectorFlowService sectorFlowService,
    ILogger<SectorFlowController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<SectorFlowResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SectorFlowResponse>> Get(CancellationToken cancellationToken) =>
        Ok(await sectorFlowService.GetLatestAsync(cancellationToken));

    [HttpPost("sync")]
    [ProducesResponseType<SectorFlowSyncSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<SectorFlowSyncSummary>> Sync(CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await sectorFlowService.SyncLastYearAsync(cancellationToken));
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "NSDL sector-flow import returned no readable reports.");
            return Problem(
                title: "NSDL sector-flow import failed",
                detail: "No readable reports were returned. Existing database records were kept.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
}
