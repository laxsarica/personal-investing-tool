using Microsoft.AspNetCore.Mvc;
using ScreenEdge.Api.Services;

namespace ScreenEdge.Api.Controllers;

[ApiController]
[Route("api/sector-flow")]
public sealed class SectorFlowController(
    NsdlSectorFlowService sectorFlowService,
    ILogger<SectorFlowController> logger) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<SectorFlowResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<SectorFlowResponse>> Get(CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await sectorFlowService.GetLatestAsync(cancellationToken));
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "NSDL sector flow source is unavailable.");
            return Problem(
                title: "NSDL sector flow data is temporarily unavailable",
                detail: "The NSDL report could not be loaded. Try again later.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
}
