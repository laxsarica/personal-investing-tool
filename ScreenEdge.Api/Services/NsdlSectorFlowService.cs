using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;

namespace ScreenEdge.Api.Services;

public sealed class NsdlSectorFlowService(
    HttpClient httpClient,
    IMemoryCache cache,
    ILogger<NsdlSectorFlowService> logger)
{
    private const string ReportBase = "https://pilot.fpi.nsdl.co.in/StaticReports/Fortnightly_Sector_wise_FII_Investment_Data/FIIInvestSector_{0}.html";
    private const string CacheKey = "nsdl-sector-flow-periods-v1";
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public async Task<SectorFlowResponse> GetLatestAsync(CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(CacheKey, out SectorFlowResponse? cached) && cached is not null)
            return cached;

        var candidates = GetReportDates(DateTime.UtcNow.Date).ToArray();
        var periods = new List<SectorFlowPeriod>();
        foreach (var date in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var url = string.Format(Invariant, ReportBase, date.ToString("MMMdyyyy", Invariant));
            try
            {
                using var response = await httpClient.GetAsync(url, cancellationToken);
                if (!response.IsSuccessStatusCode)
                    continue;

                var html = await response.Content.ReadAsStringAsync(cancellationToken);
                var rows = ParseRows(html);
                if (rows.Count == 0)
                {
                    logger.LogWarning("NSDL report {ReportUrl} was reachable but had no usable equity rows.", url);
                    continue;
                }

                var start = date.Day == 15 ? new DateTime(date.Year, date.Month, 1) : new DateTime(date.Year, date.Month, 16);
                periods.Add(new SectorFlowPeriod(
                    date.ToString("yyyy-MM-dd", Invariant),
                    $"{start:dd MMM} – {date:dd MMM yyyy}",
                    url,
                    rows));
                if (periods.Count == 12)
                    break;
            }
            catch (HttpRequestException ex)
            {
                logger.LogInformation(ex, "NSDL report not available for candidate date {ReportDate}.", date);
            }
        }

        if (periods.Count == 0)
            throw new InvalidOperationException("NSDL did not return a readable fortnightly sector report.");

        var result = new SectorFlowResponse(
            DateTimeOffset.UtcNow,
            "NSDL FPI Fortnightly Sector-wise Investment Data",
            "INR crore",
            periods);
        cache.Set(CacheKey, result, TimeSpan.FromHours(3));
        return result;
    }

    private static IEnumerable<DateTime> GetReportDates(DateTime today)
    {
        for (var offset = 0; offset < 14; offset++)
        {
            var month = new DateTime(today.Year, today.Month, 1).AddMonths(-offset);
            var monthEnd = new DateTime(month.Year, month.Month, DateTime.DaysInMonth(month.Year, month.Month));
            if (monthEnd <= today) yield return monthEnd;
            var midMonth = new DateTime(month.Year, month.Month, 15);
            if (midMonth <= today) yield return midMonth;
        }
    }

    private static List<SectorFlowRow> ParseRows(string html)
    {
        var result = new List<SectorFlowRow>();
        foreach (Match rowMatch in Regex.Matches(html, "<tr\\b[^>]*>(.*?)</tr>", RegexOptions.IgnoreCase | RegexOptions.Singleline))
        {
            var cells = Regex.Matches(rowMatch.Groups[1].Value, "<t[dh]\\b[^>]*>(.*?)</t[dh]>", RegexOptions.IgnoreCase | RegexOptions.Singleline)
                .Cast<Match>()
                .Select(m => CleanCell(m.Groups[1].Value)).ToArray();

            // NSDL's table is: serial, sector, then 8 groups of 12 values.
            // Group 5 is current-fortnight equity net investment (INR Cr);
            // group 7 is ending equity AUC (INR Cr).
            if (cells.Length < 98 || cells[1].Length == 0 ||
                !TryParseNumber(cells[50], out var netFlow) ||
                !TryParseNumber(cells[74], out var auc))
                continue;

            var sector = cells[1];
            if (sector.Equals("Sectors", StringComparison.OrdinalIgnoreCase) ||
                sector.Equals("Grand Total", StringComparison.OrdinalIgnoreCase))
                continue;

            result.Add(new SectorFlowRow(sector, netFlow, auc));
        }

        return result;
    }

    private static string CleanCell(string value)
    {
        var withoutTags = Regex.Replace(value, "<[^>]+>", " ");
        return WebUtility.HtmlDecode(withoutTags).Replace("\\u00a0", " ").Trim();
    }

    private static bool TryParseNumber(string value, out decimal number)
    {
        var normalized = value.Replace(",", "").Replace("−", "-").Trim();
        return decimal.TryParse(normalized, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, Invariant, out number);
    }
}

public sealed record SectorFlowResponse(
    DateTimeOffset RetrievedAtUtc,
    string SourceName,
    string Unit,
    IReadOnlyList<SectorFlowPeriod> Periods);

public sealed record SectorFlowPeriod(
    string ReportDate,
    string PeriodLabel,
    string SourceUrl,
    IReadOnlyList<SectorFlowRow> Rows);

public sealed record SectorFlowRow(string Sector, decimal NetEquityFlowCr, decimal EquityAucCr);
