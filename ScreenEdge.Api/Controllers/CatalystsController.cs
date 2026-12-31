using Microsoft.AspNetCore.Mvc;
using ScreenEdge.Api.Services;

namespace ScreenEdge.Api.Controllers;

[ApiController]
[Route("api/catalysts")]
public sealed class CatalystsController(CatalystManager manager) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCatalystRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await manager.UpsertAsync(request, cancellationToken);
            return result.Created
                ? Created($"/api/catalysts/{result.Event.Id}", result.Event)
                : Ok(result.Event);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
    }

    [HttpGet]
    public async Task<ActionResult<CatalystSearchResponse>> Search(
        [FromQuery] string? eventType,
        [FromQuery] string? symbol,
        [FromQuery] string? search,
        [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default) =>
        Ok(await manager.SearchAsync(eventType, symbol, search, from, to, page, pageSize, cancellationToken));

    [HttpGet("{symbol}/history")]
    public async Task<ActionResult<IReadOnlyList<CatalystEventDto>>> GetHistory(
        string symbol, CancellationToken cancellationToken) =>
        Ok(await manager.GetHistoryAsync(symbol, cancellationToken));
}
