import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { SectorFlowPeriod, SectorFlowResponse, SectorFlowRow, SectorFlowService } from './sector-flow.service';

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
  error = '';
  view: 'overview' | 'matrix' = 'matrix';
  search = '';

  constructor(private service: SectorFlowService) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.error = '';
    this.service.getPeriods().subscribe({
      next: data => { this.data = data; this.loading = false; },
      error: () => { this.error = 'NSDL could not be reached. The view does not substitute sample values.'; this.loading = false; }
    });
  }

  get current(): SectorFlowPeriod | null { return this.data?.periods[0] ?? null; }

  get rows(): SectorFlowRow[] {
    const rows = this.current?.rows ?? [];
    const query = this.search.trim().toLowerCase();
    return query ? rows.filter(row => row.sector.toLowerCase().includes(query)) : rows;
  }

  get inflows(): number { return (this.current?.rows ?? []).filter(row => row.netEquityFlowCr > 0).length; }
  get totalFlow(): number { return (this.current?.rows ?? []).reduce((sum, row) => sum + row.netEquityFlowCr, 0); }
  get strongestInflow(): SectorFlowRow | null {
    return [...(this.current?.rows ?? [])].sort((a, b) => b.netEquityFlowCr - a.netEquityFlowCr)[0] ?? null;
  }
  get strongestOutflow(): SectorFlowRow | null {
    return [...(this.current?.rows ?? [])].sort((a, b) => a.netEquityFlowCr - b.netEquityFlowCr)[0] ?? null;
  }

  flowRatio(row: SectorFlowRow): number {
    return row.equityAucCr ? row.netEquityFlowCr / row.equityAucCr * 100 : 0;
  }

  formatCr(value: number): string {
    return new Intl.NumberFormat('en-IN', { maximumFractionDigits: 0 }).format(Math.abs(value));
  }

  sign(value: number): string { return value > 0 ? '+' : value < 0 ? '−' : ''; }

  flowAt(period: SectorFlowPeriod, sector: string): number | null {
    return period.rows.find(row => row.sector === sector)?.netEquityFlowCr ?? null;
  }

  streakFor(sector: string): string {
    const periods = this.data?.periods ?? [];
    const latest = this.flowAt(periods[0], sector);
    if (latest === null || latest === 0) return '0× flat';
    const direction = Math.sign(latest);
    let count = 0;
    for (const period of periods) {
      const flow = this.flowAt(period, sector);
      if (flow === null || Math.sign(flow) !== direction) break;
      count++;
    }
    return `${count}× ${direction > 0 ? 'inflow' : 'outflow'}`;
  }

  barWidth(value: number): number {
    const maximum = Math.max(...(this.current?.rows ?? []).map(row => Math.abs(row.netEquityFlowCr)), 1);
    return Math.max(2, Math.abs(value) / maximum * 100);
  }

  trackPeriod(_: number, period: SectorFlowPeriod): string { return period.reportDate; }
}
