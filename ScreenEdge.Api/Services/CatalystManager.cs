using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using ScreenEdge.Entity;
using ScreenEdge.Entity.Entities;

namespace ScreenEdge.Api.Services;

public sealed record CatalystStockRequest(
    string Symbol,
    string Sector,
    decimal? AnnualRevenue,
    string? RevenuePeriod,
    decimal? OrderToRevenuePercent,
    string? ImpactDescription,
    string? BeneficiaryType,
    string? CompanyName = null,
    string? BseCode = null,
    string? Isin = null);

public sealed record CreateCatalystRequest(
    string EventType,
    string EventStage,
    string Title,
    string? Description,
    DateTimeOffset AnnouncementDate,
    DateOnly? EffectiveDate,
    decimal? OrderValue,
    string SourceUrl,
    string SourceType,
    string? EarningsImpact,
    string? Risks,
    IReadOnlyList<CatalystStockRequest>? Stocks);

public sealed record CatalystPerformanceDto(
    DateOnly? BasePriceDate, decimal? BasePrice,
    decimal? Price1D, decimal? Price7D, decimal? Price30D, decimal? Price90D,
    decimal? Return1D, decimal? Return7D, decimal? Return30D, decimal? Return90D,
    DateTimeOffset? LastUpdatedAt);

public sealed record CatalystStockDto(
    string Symbol, string Sector, decimal? AnnualRevenue, string? RevenuePeriod,
    decimal? OrderToRevenuePercent, string? ImpactDescription, string BeneficiaryType,
    CatalystPerformanceDto? Performance);

public sealed record CatalystEventDto(
    Guid Id, string EventType, string EventStage, string Title, string? Description,
    DateTimeOffset AnnouncementDate, DateOnly? EffectiveDate, decimal? OrderValue,
    string SourceUrl, string SourceType, string? EarningsImpact, string? Risks,
    DateTimeOffset CreatedAt, IReadOnlyList<CatalystStockDto> Stocks);

public sealed record CatalystSearchResponse(
    int TotalEvents, int UniqueStocks, int OrderEvents, int Page, int PageSize,
    IReadOnlyList<CatalystEventDto> Items);

public sealed class CatalystManager(AppDbContext dbContext)
{
    private static readonly HashSet<string> EventTypes = new(StringComparer.OrdinalIgnoreCase)
        { "ORDER", "POLICY", "NSE_LISTING" };

    public async Task<CatalystSearchResponse> SearchAsync(
        string? eventType, string? symbol, string? search, DateTimeOffset? from,
        DateTimeOffset? to, int page, int pageSize, CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var query = dbContext.CatalystEvents.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(eventType))
            query = query.Where(item => item.EventType == eventType.Trim().ToUpperInvariant());
        if (from.HasValue) query = query.Where(item => item.AnnouncementDate >= from.Value);
        if (to.HasValue) query = query.Where(item => item.AnnouncementDate <= to.Value);
        if (!string.IsNullOrWhiteSpace(symbol))
        {
            var normalizedSymbol = symbol.Trim().ToUpperInvariant();
            query = query.Where(item => item.StockMappings.Any(stock => stock.Symbol == normalizedSymbol));
        }
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => EF.Functions.ILike(item.Title, $"%{term}%") ||
                EF.Functions.ILike(item.Description ?? string.Empty, $"%{term}%") ||
                item.StockMappings.Any(stock => EF.Functions.ILike(stock.Symbol, $"%{term}%")));
        }

        var totalEvents = await query.CountAsync(cancellationToken);
        var uniqueStocks = await query.SelectMany(item => item.StockMappings.Select(stock => stock.Symbol))
            .Distinct().CountAsync(cancellationToken);
        var orderEvents = await query.CountAsync(item => item.EventType == "ORDER", cancellationToken);
        var events = await query.OrderByDescending(item => item.AnnouncementDate)
            .ThenByDescending(item => item.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Include(item => item.StockMappings).ThenInclude(stock => stock.Performance)
            .ToListAsync(cancellationToken);
        return new CatalystSearchResponse(totalEvents, uniqueStocks, orderEvents, page, pageSize,
            events.Select(item => ToDto(item)).ToList());
    }

    public async Task<IReadOnlyList<CatalystEventDto>> GetHistoryAsync(string symbol, CancellationToken cancellationToken)
    {
        var normalized = symbol.Trim().ToUpperInvariant();
        var events = await dbContext.CatalystEvents.AsNoTracking()
            .Where(item => item.StockMappings.Any(stock => stock.Symbol == normalized))
            .Include(item => item.StockMappings).ThenInclude(stock => stock.Performance)
            .OrderByDescending(item => item.AnnouncementDate)
            .ToListAsync(cancellationToken);
        return events.Select(item => ToDto(item, normalized)).ToList();
    }

    public async Task<(CatalystEventDto Event, bool Created)> UpsertAsync(CreateCatalystRequest request, CancellationToken cancellationToken)
    {
        var eventType = request.EventType.Trim().ToUpperInvariant();
        if (!EventTypes.Contains(eventType)) throw new ArgumentException("eventType must be ORDER, POLICY, or NSE_LISTING.");
        var eventStage = request.EventStage?.Trim();
        var title = request.Title?.Trim();
        var sourceUrl = request.SourceUrl?.Trim();
        var sourceType = request.SourceType?.Trim();
        if (string.IsNullOrWhiteSpace(eventStage) || eventStage.Length > 50) throw new ArgumentException("eventStage is required and must be at most 50 characters.");
        if (string.IsNullOrWhiteSpace(title)) throw new ArgumentException("title is required.");
        if (string.IsNullOrWhiteSpace(sourceType) || sourceType.Length > 30) throw new ArgumentException("sourceType is required and must be at most 30 characters.");
        if (!Uri.TryCreate(sourceUrl, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            throw new ArgumentException("sourceUrl must be an absolute HTTP or HTTPS URL.");
        if (request.OrderValue < 0) throw new ArgumentException("orderValue cannot be negative.");

        var announcement = request.AnnouncementDate.ToUniversalTime();
        var keyPayload = string.Join("|", eventType, uri.AbsoluteUri.TrimEnd('/').ToLowerInvariant(),
            Normalize(title), announcement.ToString("O"));
        var idempotencyKey = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(keyPayload))).ToLowerInvariant();
        var existing = await dbContext.CatalystEvents
            .Include(item => item.StockMappings).ThenInclude(stock => stock.Performance)
            .SingleOrDefaultAsync(item => item.IdempotencyKey == idempotencyKey, cancellationToken);
        var created = existing is null;
        var catalyst = existing ?? new CatalystEvent
        {
            Id = Guid.NewGuid(), IdempotencyKey = idempotencyKey, CreatedAt = DateTimeOffset.UtcNow
        };
        catalyst.EventType = eventType;
        catalyst.EventStage = eventStage;
        catalyst.Title = title;
        catalyst.Description = request.Description?.Trim();
        catalyst.AnnouncementDate = announcement;
        catalyst.EffectiveDate = request.EffectiveDate;
        catalyst.OrderValue = request.OrderValue;
        catalyst.SourceUrl = uri.AbsoluteUri;
        catalyst.SourceType = sourceType;
        catalyst.EarningsImpact = request.EarningsImpact?.Trim();
        catalyst.Risks = request.Risks?.Trim();
        if (created) dbContext.CatalystEvents.Add(catalyst);

        foreach (var stockRequest in (request.Stocks ?? Array.Empty<CatalystStockRequest>())
                     .GroupBy(item => item.Symbol.Trim(), StringComparer.OrdinalIgnoreCase).Select(group => group.Last()))
        {
            var symbol = stockRequest.Symbol.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(symbol) || symbol.Length > 30) throw new ArgumentException("Each stock needs a valid symbol of at most 30 characters.");
            var stock = await dbContext.DistinctStocks
                .SingleOrDefaultAsync(item => item.Symbol.ToUpper() == symbol, cancellationToken);
            if (stock is null && eventType == "NSE_LISTING")
            {
                stock = new DistinctStock
                {
                    Symbol = symbol,
                    CompanyName = string.IsNullOrWhiteSpace(stockRequest.CompanyName) ? symbol : stockRequest.CompanyName.Trim(),
                    BseCode = stockRequest.BseCode?.Trim(),
                    Isin = stockRequest.Isin?.Trim().ToUpperInvariant(),
                    Exchange = "NSE",
                    TotalTradingDays = 0
                };
                dbContext.DistinctStocks.Add(stock);
            }
            else if (stock is null)
            {
                throw new ArgumentException($"Stock symbol '{symbol}' was not found in the stock master.");
            }
            else if (eventType == "NSE_LISTING")
            {
                if (!string.IsNullOrWhiteSpace(stockRequest.CompanyName)) stock.CompanyName = stockRequest.CompanyName.Trim();
                if (!string.IsNullOrWhiteSpace(stockRequest.BseCode)) stock.BseCode = stockRequest.BseCode.Trim();
                if (!string.IsNullOrWhiteSpace(stockRequest.Isin)) stock.Isin = stockRequest.Isin.Trim().ToUpperInvariant();
            }
            var sector = stockRequest.Sector?.Trim();
            if (string.IsNullOrWhiteSpace(sector))
                sector = await dbContext.StockSectorMappings.AsNoTracking()
                    .Where(item => item.Symbol == stock.Symbol).Select(item => item.Sector).FirstOrDefaultAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(sector)) throw new ArgumentException($"Sector is required for {symbol}; add a sector map first or pass the sector.");
            if (sector.Length > 100) throw new ArgumentException($"Sector for {symbol} must be at most 100 characters.");
            if (stockRequest.AnnualRevenue < 0) throw new ArgumentException($"annualRevenue cannot be negative for {symbol}.");
            var ratio = stockRequest.OrderToRevenuePercent;
            if (!ratio.HasValue && request.OrderValue.HasValue && stockRequest.AnnualRevenue > 0)
                ratio = request.OrderValue.Value / stockRequest.AnnualRevenue.Value * 100m;
            var beneficiaryType = string.IsNullOrWhiteSpace(stockRequest.BeneficiaryType)
                ? eventType == "POLICY" ? "POTENTIAL" : "CONFIRMED"
                : stockRequest.BeneficiaryType.Trim().ToUpperInvariant();
            if (beneficiaryType is not ("CONFIRMED" or "POTENTIAL"))
                throw new ArgumentException("beneficiaryType must be CONFIRMED or POTENTIAL.");

            var mapping = catalyst.StockMappings.SingleOrDefault(item => item.Symbol == stock.Symbol);
            if (mapping is null)
            {
                mapping = new CatalystStockMapping { Id = Guid.NewGuid(), CatalystId = catalyst.Id, Symbol = stock.Symbol };
                catalyst.StockMappings.Add(mapping);
            }
            mapping.Sector = sector;
            mapping.AnnualRevenue = stockRequest.AnnualRevenue;
            mapping.RevenuePeriod = stockRequest.RevenuePeriod?.Trim();
            mapping.OrderToRevenuePercent = ratio;
            mapping.ImpactDescription = stockRequest.ImpactDescription?.Trim();
            mapping.BeneficiaryType = beneficiaryType;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return (ToDto(catalyst), created);
    }

    private static CatalystEventDto ToDto(CatalystEvent item, string? symbol = null) => new(
        item.Id, item.EventType, item.EventStage, item.Title, item.Description,
        item.AnnouncementDate, item.EffectiveDate, item.OrderValue, item.SourceUrl,
        item.SourceType, item.EarningsImpact, item.Risks, item.CreatedAt,
        item.StockMappings.Where(stock => symbol is null || stock.Symbol == symbol)
            .Select(stock => new CatalystStockDto(stock.Symbol, stock.Sector, stock.AnnualRevenue,
                stock.RevenuePeriod, stock.OrderToRevenuePercent, stock.ImpactDescription,
                stock.BeneficiaryType, stock.Performance is null ? null : new CatalystPerformanceDto(
                    stock.Performance.BasePriceDate, stock.Performance.BasePrice,
                    stock.Performance.Price1D, stock.Performance.Price7D, stock.Performance.Price30D, stock.Performance.Price90D,
                    stock.Performance.Return1D, stock.Performance.Return7D, stock.Performance.Return30D, stock.Performance.Return90D,
                    stock.Performance.LastUpdatedAt))).ToList());

    private static string Normalize(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToLowerInvariant();
}
