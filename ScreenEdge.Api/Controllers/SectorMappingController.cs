using Microsoft.AspNetCore.Mvc;
using ScreenEdge.Api.Services;

namespace ScreenEdge.Api.Controllers;

public sealed record SaveSectorMappingRequest(string Sector, string Symbol);

[ApiController]
[Route("api/sector-mapping")]
public sealed class SectorMappingController(SectorMappingManager manager) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<SectorMappingPageData>> Get(CancellationToken cancellationToken) =>
        Ok(await manager.GetPageDataAsync(cancellationToken));

    [HttpGet("stocks")]
    public async Task<ActionResult<IReadOnlyList<StockLookupItem>>> SearchStocks(
        [FromQuery] string? q,
        CancellationToken cancellationToken) =>
        Ok(await manager.SearchStocksAsync(q, cancellationToken));

    [HttpPut]
    public async Task<ActionResult<SectorMappingItem>> Save(
        [FromBody] SaveSectorMappingRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await manager.UpsertAsync(request.Sector, request.Symbol, cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken) =>
        await manager.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
