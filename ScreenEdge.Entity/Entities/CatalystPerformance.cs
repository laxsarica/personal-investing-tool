namespace ScreenEdge.Entity.Entities;

public sealed class CatalystPerformance
{
    public Guid Id { get; set; }
    public Guid MappingId { get; set; }
    public CatalystStockMapping StockMapping { get; set; } = null!;
    public DateOnly? BasePriceDate { get; set; }
    public decimal? BasePrice { get; set; }
    public decimal? Price1D { get; set; }
    public decimal? Price7D { get; set; }
    public decimal? Price30D { get; set; }
    public decimal? Price90D { get; set; }
    public decimal? Return1D { get; set; }
    public decimal? Return7D { get; set; }
    public decimal? Return30D { get; set; }
    public decimal? Return90D { get; set; }
    public DateTimeOffset? LastUpdatedAt { get; set; }
}
