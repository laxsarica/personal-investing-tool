using Microsoft.EntityFrameworkCore;
using ScreenEdge.Entity;
using ScreenEdge.Entity.Entities;

namespace ScreenEdge.Api.Services;

public sealed record SectorMappingItem(long Id, string Sector, string Symbol);
public sealed record SectorMappingPageData(IReadOnlyList<string> Sectors, IReadOnlyList<SectorMappingItem> Mappings);
public sealed record StockLookupItem(string Symbol, string CompanyName);

public sealed class SectorMappingManager(AppDbContext dbContext)
{
    public static readonly IReadOnlyList<string> Sectors = Array.AsReadOnly(new[]
    {
        "Financial Services",
        "Consumer Services",
        "Information Technology",
        "Fast Moving Consumer Goods",
        "Healthcare",
        "Automobile and Auto Components",
        "Others",
        "Realty",
        "Media, Entertainment & Publication",
        "Construction Materials",
        "Textiles",
        "Sovereign",
        "Utilities",
        "Diversified",
        "Forest Materials",
        "Consumer Durables",
        "Capital Goods",
        "Construction",
        "Telecommunication",
        "Chemicals",
        "Metals & Mining",
        "Services",
        "Oil, Gas & Consumable Fuels",
        "Power"
    });

    public async Task<SectorMappingPageData> GetPageDataAsync(CancellationToken cancellationToken)
    {
        var mappings = await dbContext.StockSectorMappings.AsNoTracking()
            .OrderBy(mapping => mapping.Sector)
            .ThenBy(mapping => mapping.Symbol)
            .Select(mapping => new SectorMappingItem(mapping.Id, mapping.Sector, mapping.Symbol))
            .ToListAsync(cancellationToken);
        return new SectorMappingPageData(Sectors, mappings);
    }

    public async Task<IReadOnlyList<StockLookupItem>> SearchStocksAsync(string? query, CancellationToken cancellationToken)
    {
        var stocks = dbContext.DistinctStocks.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            stocks = stocks.Where(stock =>
                EF.Functions.ILike(stock.Symbol, $"%{term}%") ||
                EF.Functions.ILike(stock.CompanyName, $"%{term}%"));
        }

        return await stocks.OrderBy(stock => stock.Symbol)
            .Take(30)
            .Select(stock => new StockLookupItem(stock.Symbol, stock.CompanyName))
            .ToListAsync(cancellationToken);
    }

    public async Task<SectorMappingItem> UpsertAsync(string sector, string symbol, CancellationToken cancellationToken)
    {
        var normalizedSector = sector.Trim();
        if (!Sectors.Contains(normalizedSector, StringComparer.Ordinal))
            throw new ArgumentException("Select one of the 24 SectorFlow sectors.", nameof(sector));

        var normalizedSymbol = symbol.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(normalizedSymbol))
            throw new ArgumentException("Enter a stock symbol.", nameof(symbol));

        var stock = await dbContext.DistinctStocks.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Symbol.ToUpper() == normalizedSymbol, cancellationToken);
        if (stock is null)
            throw new KeyNotFoundException("The symbol was not found in the distinct stock table.");

        var mapping = await dbContext.StockSectorMappings
            .SingleOrDefaultAsync(item => item.Symbol == stock.Symbol, cancellationToken);
        if (mapping is null)
        {
            mapping = new StockSectorMapping { Symbol = stock.Symbol, Sector = normalizedSector };
            dbContext.StockSectorMappings.Add(mapping);
        }
        else
        {
            mapping.Sector = normalizedSector;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new SectorMappingItem(mapping.Id, mapping.Sector, mapping.Symbol);
    }

    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken)
    {
        var mapping = await dbContext.StockSectorMappings.FindAsync([id], cancellationToken);
        if (mapping is null) return false;
        dbContext.StockSectorMappings.Remove(mapping);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
