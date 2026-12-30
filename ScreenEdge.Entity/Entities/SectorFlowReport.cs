namespace ScreenEdge.Entity.Entities;

public sealed class SectorFlowReport
{
    public long Id { get; set; }
    public DateTime ReportDate { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public string SourceUrl { get; set; } = string.Empty;
    public string ContentSha256 { get; set; } = string.Empty;
    public string RawHtml { get; set; } = string.Empty;
    public DateTime ImportedAtUtc { get; set; }
    public ICollection<SectorFlowSnapshot> Rows { get; set; } = new List<SectorFlowSnapshot>();
}
