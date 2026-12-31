namespace ScreenEdge.Entity.Entities;

public sealed class CatalystStockMapping
{
    public Guid Id { get; set; }
    public Guid CatalystId { get; set; }
    public CatalystEvent CatalystEvent { get; set; } = null!;
    public string Symbol { get; set; } = string.Empty;
    public string Sector { get; set; } = string.Empty;
    public decimal? AnnualRevenue { get; set; }
    public string? RevenuePeriod { get; set; }
    public decimal? OrderToRevenuePercent { get; set; }
    public string? ImpactDescription { get; set; }
    public string BeneficiaryType { get; set; } = "CONFIRMED";
    public CatalystPerformance? Performance { get; set; }
}
