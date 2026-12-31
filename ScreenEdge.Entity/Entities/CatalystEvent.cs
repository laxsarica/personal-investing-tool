namespace ScreenEdge.Entity.Entities;

public sealed class CatalystEvent
{
    public Guid Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string EventStage { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset AnnouncementDate { get; set; }
    public DateOnly? EffectiveDate { get; set; }
    public decimal? OrderValue { get; set; }
    public string SourceUrl { get; set; } = string.Empty;
    public string SourceType { get; set; } = string.Empty;
    public string? EarningsImpact { get; set; }
    public string? Risks { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public ICollection<CatalystStockMapping> StockMappings { get; set; } = new List<CatalystStockMapping>();
}
