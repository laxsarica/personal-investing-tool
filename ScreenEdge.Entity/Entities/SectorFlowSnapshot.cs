namespace ScreenEdge.Entity.Entities;

public sealed class SectorFlowSnapshot
{
    public long Id { get; set; }
    public long SectorFlowReportId { get; set; }
    public string Sector { get; set; } = string.Empty;
    public decimal NetEquityFlowCr { get; set; }
    public decimal EquityAucCr { get; set; }
    public SectorFlowReport Report { get; set; } = null!;
}
