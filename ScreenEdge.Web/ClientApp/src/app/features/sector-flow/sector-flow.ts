import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { SectorFlowPeriod, SectorFlowResponse, SectorFlowRow, SectorFlowService } from './sector-flow.service';

interface SectorViewRow extends SectorFlowRow {
  previousFlowCr: number | null;
  ratio: number;
  recentFlows: number[];
  positivePeriods: number;
}

@Component({
  selector: 'app-sector-flow',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './sector-flow.html',
  styleUrl: './sector-flow.css'
})
export class SectorFlowComponent implements OnInit {
  data: SectorFlowResponse | null = null;
  loading = true;
  syncing = false;
  error = '';
  syncMessage = '';
  view: 'overview' | 'matrix' = 'overview';
  selectedPeriodIndex = 0;
  search = '';
  matrixSearch = '';
  sortBy: 'flow' | 'relative' | 'persistence' = 'flow';

  constructor(private service: SectorFlowService) {}
  ngOnInit(): void { this.load(); }

  load(): void {
    this.loading = true;
    this.error = '';
    this.service.getPeriods().subscribe({
      next: data => {
        this.data = data;
        this.selectedPeriodIndex = Math.min(this.selectedPeriodIndex, Math.max(data.periods.length - 1, 0));
        this.loading = false;
        if (!data.periods.length) this.error = 'No NSDL reports are stored yet. Start the 12-month import.';
      },
      error: () => { this.error = 'Could not load the stored NSDL sector reports.'; this.loading = false; }
    });
  }

  sync(): void {
    if (this.syncing) return;
    this.syncing = true;
    this.syncMessage = '';
    this.service.syncLast12Months().subscribe({
      next: result => {
        this.syncing = false;
        this.syncMessage = `Imported ${result.reportCount} reports and ${result.rowCount} sector records into the database.`;
        this.selectedPeriodIndex = 0;
        this.load();
      },
      error: () => {
        this.syncing = false;
        this.syncMessage = 'NSDL import failed. Existing database records were kept.';
      }
    });
  }

  get periods(): SectorFlowPeriod[] { return this.data?.periods ?? []; }
  get current(): SectorFlowPeriod | null { return this.periods[this.selectedPeriodIndex] ?? null; }
  get lastImportedAt(): Date | null {
    return this.data?.lastImportedAtUtc ? new Date(this.data.lastImportedAtUtc) : null;
  }

  get sectorRows(): SectorViewRow[] {
    if (!this.current) return [];
    const previous = this.periods[this.selectedPeriodIndex + 1];
    const rows = this.current.rows.map(row => {
      const recentFlows = this.periods.slice(this.selectedPeriodIndex, this.selectedPeriodIndex + 3)
        .map(period => period.rows.find(item => item.sector === row.sector)?.netEquityFlowCr ?? 0);
      return {
        ...row,
        previousFlowCr: previous?.rows.find(item => item.sector === row.sector)?.netEquityFlowCr ?? null,
        ratio: row.equityAucCr ? row.netEquityFlowCr / row.equityAucCr * 100 : 0,
        recentFlows,
        positivePeriods: recentFlows.filter(value => value > 0).length
      };
    });
    const query = this.search.trim().toLowerCase();
    const filtered = query ? rows.filter(row => row.sector.toLowerCase().includes(query)) : rows;
    return filtered.sort((a, b) => this.sortBy === 'relative'
      ? b.ratio - a.ratio
      : this.sortBy === 'persistence'
        ? b.positivePeriods - a.positivePeriods || b.netEquityFlowCr - a.netEquityFlowCr
        : b.netEquityFlowCr - a.netEquityFlowCr);
  }

  get matrixRows(): SectorFlowRow[] {
    const names = new Set(this.periods.flatMap(period => period.rows.map(row => row.sector)));
    const query = this.matrixSearch.trim().toLowerCase();
    return [...names].filter(name => name.toLowerCase().includes(query))
      .sort((a, b) => a.localeCompare(b))
      .map(sector => ({ sector, netEquityFlowCr: this.flowAt(this.periods[0], sector) ?? 0, equityAucCr: 0 }));
  }

  get totalFlow(): number { return this.sectorRows.reduce((sum, row) => sum + row.netEquityFlowCr, 0); }
  get inflowCount(): number { return this.sectorRows.filter(row => row.netEquityFlowCr > 0).length; }
  get outflowCount(): number { return this.sectorRows.filter(row => row.netEquityFlowCr < 0).length; }
  get strongestInflow(): SectorViewRow | null {
    return this.sectorRows.filter(row => row.netEquityFlowCr > 0).sort((a, b) => b.netEquityFlowCr - a.netEquityFlowCr)[0] ?? null;
  }
  get strongestOutflow(): SectorViewRow | null {
    return this.sectorRows.filter(row => row.netEquityFlowCr < 0).sort((a, b) => a.netEquityFlowCr - b.netEquityFlowCr)[0] ?? null;
  }
  get flowMapRows(): SectorViewRow[] {
    return [...this.sectorRows].sort((a, b) => Math.abs(b.netEquityFlowCr) - Math.abs(a.netEquityFlowCr)).slice(0, 8);
  }
  get rotationItems(): Array<SectorViewRow & { label: string; tone: string }> {
    const sorted = [...this.sectorRows].sort((a, b) => b.ratio - a.ratio);
    return [
      ...sorted.filter(row => row.netEquityFlowCr > 0).slice(0, 4).map(row => ({ ...row, label: 'Inflow leader', tone: 'in' })),
      ...sorted.filter(row => row.netEquityFlowCr < 0).slice(-2).reverse().map(row => ({ ...row, label: 'Outflow leader', tone: 'out' }))
    ];
  }

  flowAt(period: SectorFlowPeriod | undefined, sector: string): number | null {
    return period?.rows.find(row => row.sector === sector)?.netEquityFlowCr ?? null;
  }
  streakFor(sector: string): string {
    const values = this.periods.map(period => this.flowAt(period, sector));
    const latest = values[0];
    if (latest === null || latest === undefined || latest === 0) return '0× FLAT';
    const direction = Math.sign(latest);
    let count = 0;
    for (const value of values) {
      if (value === null || Math.sign(value) !== direction) break;
      count++;
    }
    return `${count}× ${direction > 0 ? 'BUY' : 'SELL'}`;
  }
  maxAbsFlow(): number {
    return Math.max(...this.periods.flatMap(period => period.rows.map(row => Math.abs(row.netEquityFlowCr))), 1);
  }
  barWidth(value: number): number { return Math.max(2, Math.abs(value) / this.maxAbsFlow() * 100); }
  sparkHeight(value: number): number { return 7 + Math.min(Math.abs(value) / this.maxAbsFlow() * 18, 18); }
  heatClass(value: number | null): string {
    if (value === null || value === 0) return 'heat-zero';
    const maximum = this.maxAbsFlow();
    const band = Math.max(1, Math.ceil(Math.abs(value) / maximum * 4));
    return value > 0 ? `heat-in heat-${band}` : `heat-out heat-${band}`;
  }
  sectorInitials(sector: string): string {
    return sector.split(/[ &]/).filter(Boolean).slice(0, 2).map(word => word[0]).join('');
  }
  formatCr(value: number): string {
    return new Intl.NumberFormat('en-IN', { maximumFractionDigits: 0 }).format(Math.abs(value));
  }
  sign(value: number): string { return value > 0 ? '+' : value < 0 ? '−' : ''; }
  ratioText(value: number): string { return `${value > 0 ? '+' : ''}${value.toFixed(2)}%`; }
  previousFlowText(value: number | null): string { return value === null ? '—' : `${this.sign(value)}₹${this.formatCr(value)}`; }
  trackPeriod(_: number, period: SectorFlowPeriod): string { return period.reportDate; }

  exportCsv(): void {
    const content = [
      'Sector,Net equity flow INR Cr,Flow/AUC %,Equity AUC INR Cr,Previous period INR Cr,Positive recent periods',
      ...this.sectorRows.map(row => [
        `"${row.sector.replaceAll('"', '""')}"`,
        row.netEquityFlowCr,
        row.ratio.toFixed(3),
        row.equityAucCr,
        row.previousFlowCr ?? '',
        row.positivePeriods
      ].join(','))
    ].join('\\n');
    const url = URL.createObjectURL(new Blob([content], { type: 'text/csv;charset=utf-8' }));
    const anchor = document.createElement('a');
    anchor.href = url;
    anchor.download = `screenedge-sector-flow-${this.current?.reportDate ?? 'data'}.csv`;
    anchor.click();
    URL.revokeObjectURL(url);
  }
}
