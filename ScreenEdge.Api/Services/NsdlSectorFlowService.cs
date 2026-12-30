using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using ScreenEdge.Entity;
using ScreenEdge.Entity.Entities;

namespace ScreenEdge.Api.Services;

public sealed class NsdlSectorFlowService(
    AppDbContext dbContext,
    HttpClient httpClient,
    ILogger<NsdlSectorFlowService> logger)
{
    private const string ReportBase = "https://pilot.fpi.nsdl.co.in/StaticReports/Fortnightly_Sector_wise_FII_Investment_Data/FIIInvestSector_{0}.html";
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public async Task<SectorFlowResponse> GetLatestAsync(CancellationToken cancellationToken)
    {
        var reportDates = await dbContext.SectorFlowReports.AsNoTracking()
            .OrderByDescending(report => report.ReportDate)
            .Select(report => report.ReportDate)
            .Take(12)
            .ToListAsync(cancellationToken);

        if (reportDates.Count == 0)
            return new SectorFlowResponse(DateTimeOffset.UtcNow, null,
                "NSDL FPI Fortnightly Sector-wise Investment Data", "INR crore", []);

        var reports = await dbContext.SectorFlowReports.AsNoTracking()
            .Include(report => report.Rows)
            .Where(report => reportDates.Contains(report.ReportDate))
            .OrderByDescending(report => report.ReportDate)
            .ToListAsync(cancellationToken);

        var periods = reports.Select(report => new SectorFlowPeriod(
            report.ReportDate.ToString("yyyy-MM-dd", Invariant),
            GetPeriodLabel(report.PeriodStart, report.PeriodEnd),
            report.SourceUrl,
            report.Rows.OrderBy(row => row.Sector)
                .Select(row => new SectorFlowRow(row.Sector, row.NetEquityFlowCr, row.EquityAucCr))
                .ToList())).ToList();

        return new SectorFlowResponse(DateTimeOffset.UtcNow, reports.Max(report => report.ImportedAtUtc),
            "NSDL FPI Fortnightly Sector-wise Investment Data", "INR crore", periods);
    }

    public async Task<SectorFlowSyncSummary> SyncLastYearAsync(CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow.Date;
        var cutoff = today.AddMonths(-12);
        var downloaded = new List<DownloadedReport>();

        foreach (var date in GetReportDates(today).Where(date => date >= cutoff))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var url = string.Format(Invariant, ReportBase, date.ToString("MMMdyyyy", Invariant));
            try
            {
                using var response = await httpClient.GetAsync(url, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    logger.LogDebug("NSDL report {ReportDate} was not found (HTTP {StatusCode}).", date, (int)response.StatusCode);
                    continue;
                }

                var html = await response.Content.ReadAsStringAsync(cancellationToken);
                var rows = ParseRows(html);
                if (rows.Count == 0)
                {
                    logger.LogWarning("NSDL report {ReportUrl} had no usable equity rows.", url);
                    continue;
                }

                var periodStart = date.Day == 15
                    ? new DateTime(date.Year, date.Month, 1)
                    : new DateTime(date.Year, date.Month, 16);
                var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(html)));
                downloaded.Add(new DownloadedReport(date, periodStart, date, url, hash, html, rows));
            }
            catch (HttpRequestException ex)
            {
                logger.LogWarning(ex, "Could not download NSDL sector report for {ReportDate}.", date);
            }
        }

        if (downloaded.Count == 0)
            throw new InvalidOperationException("NSDL did not return any readable sector reports for the last 12 months.");

        var dates = downloaded.Select(report => report.ReportDate).ToArray();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.SectorFlowReports.Where(report => dates.Contains(report.ReportDate))
            .ExecuteDeleteAsync(cancellationToken);

        var importedAt = DateTime.UtcNow;
        var entities = downloaded.Select(report => new SectorFlowReport
        {
            ReportDate = report.ReportDate,
            PeriodStart = report.PeriodStart,
            PeriodEnd = report.PeriodEnd,
            SourceUrl = report.SourceUrl,
            ContentSha256 = report.ContentSha256,
            RawHtml = report.RawHtml,
            ImportedAtUtc = importedAt,
            Rows = report.Rows.Select(row => new SectorFlowSnapshot
            {
                Sector = row.Sector,
                NetEquityFlowCr = row.NetEquityFlowCr,
                EquityAucCr = row.EquityAucCr
            }).ToList()
        }).ToList();

        await dbContext.SectorFlowReports.AddRangeAsync(entities, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var orderedDates = downloaded.Select(report => report.ReportDate).Order().ToArray();
        var summary = new SectorFlowSyncSummary(downloaded.Count, downloaded.Sum(report => report.Rows.Count),
            orderedDates[0].ToString("yyyy-MM-dd", Invariant), orderedDates[^1].ToString("yyyy-MM-dd", Invariant), importedAt);
        logger.LogInformation("Imported {ReportCount} NSDL HTML reports and {RowCount} sector rows, covering {FirstDate} through {LastDate}.",
            summary.ReportCount, summary.RowCount, summary.FirstReportDate, summary.LastReportDate);
        return summary;
    }

    private static IEnumerable<DateTime> GetReportDates(DateTime today)
    {
        for (var offset = 0; offset <= 12; offset++)
        {
            var month = new DateTime(today.Year, today.Month, 1).AddMonths(-offset);
            var monthEnd = new DateTime(month.Year, month.Month, DateTime.DaysInMonth(month.Year, month.Month));
            if (monthEnd <= today) yield return monthEnd;
            var midMonth = new DateTime(month.Year, month.Month, 15);
            if (midMonth <= today) yield return midMonth;
        }
    }

    private static List<DownloadedRow> ParseRows(string html)
    {
        var result = new List<DownloadedRow>();
        foreach (Match match in Regex.Matches(html, "<tr\\b[^>]*>(.*?)</tr>", RegexOptions.IgnoreCase | RegexOptions.Singleline))
        {
            var cells = Regex.Matches(match.Groups[1].Value, "<t[dh]\\b[^>]*>(.*?)</t[dh]>", RegexOptions.IgnoreCase | RegexOptions.Singleline)
                .Cast<Match>().Select(cell => CleanCell(cell.Groups[1].Value)).ToArray();
            // Row layout: serial + sector, then eight 12-column data groups.
            // Group 5 is current-fortnight equity net investment (INR Cr); group 7 is ending equity AUC (INR Cr).
            if (cells.Length < 98 || string.IsNullOrWhiteSpace(cells[1]) ||
                !TryParseNumber(cells[50], out var flow) || !TryParseNumber(cells[74], out var auc))
                continue;

            var sector = cells[1];
            if (sector.Equals("Sectors", StringComparison.OrdinalIgnoreCase) ||
                sector.Equals("Grand Total", StringComparison.OrdinalIgnoreCase))
                continue;
            result.Add(new DownloadedRow(sector, flow, auc));
        }
        return result;
    }

    private static string CleanCell(string value) =>
        WebUtility.HtmlDecode(Regex.Replace(value, "<[^>]+>", " ")).Trim();

    private static bool TryParseNumber(string value, out decimal number)
    {
        var normalized = value.Replace(",", "").Replace("−", "-").Trim();
        if (normalized is "" or "-" or "–") { number = 0; return true; }
        return decimal.TryParse(normalized, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, Invariant, out number);
    }

    private static string GetPeriodLabel(DateTime start, DateTime end) => $"{start:dd MMM} – {end:dd MMM yyyy}";

    private sealed record DownloadedReport(DateTime ReportDate, DateTime PeriodStart, DateTime PeriodEnd,
        string SourceUrl, string ContentSha256, string RawHtml, List<DownloadedRow> Rows);
    private sealed record DownloadedRow(string Sector, decimal NetEquityFlowCr, decimal EquityAucCr);
}

public sealed record SectorFlowResponse(DateTimeOffset RetrievedAtUtc, DateTime? LastImportedAtUtc,
    string SourceName, string Unit, IReadOnlyList<SectorFlowPeriod> Periods);
public sealed record SectorFlowPeriod(string ReportDate, string PeriodLabel, string SourceUrl,
    IReadOnlyList<SectorFlowRow> Rows);
public sealed record SectorFlowRow(string Sector, decimal NetEquityFlowCr, decimal EquityAucCr);
public sealed record SectorFlowSyncSummary(int ReportCount, int RowCount, string FirstReportDate,
    string LastReportDate, DateTime ImportedAtUtc);
