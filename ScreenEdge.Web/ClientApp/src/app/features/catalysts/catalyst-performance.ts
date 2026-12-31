import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { CatalystEvent, CatalystStock, CatalystsService } from './catalysts.service';

interface PerformanceRow { event: CatalystEvent; stock: CatalystStock; }
@Component({
  selector: 'app-catalyst-performance',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './catalyst-performance.html',
  styleUrl: './catalysts.css'
})
export class CatalystPerformanceComponent implements OnInit {
  rows: PerformanceRow[] = [];
  page = 1;
  readonly pageSize = 50;
  loading = true;
  error = '';
  constructor(private service: CatalystsService) {}
  ngOnInit(): void {
    this.service.searchAll().subscribe({
      next: result => {
        this.rows = result.items.flatMap(event => event.stocks.map(stock => ({ event, stock })));
        this.loading = false;
      },
      error: () => { this.error = 'Could not load catalyst performance.'; this.loading = false; }
    });
  }
  get visibleRows(): PerformanceRow[] {
    const start = (this.page - 1) * this.pageSize;
    return this.rows.slice(start, start + this.pageSize);
  }
  get totalPages(): number { return Math.max(1, Math.ceil(this.rows.length / this.pageSize)); }
  get rangeStart(): number { return this.rows.length ? (this.page - 1) * this.pageSize + 1 : 0; }
  get rangeEnd(): number { return Math.min(this.page * this.pageSize, this.rows.length); }
  previousPage(): void { if (this.page > 1) this.page--; }
  nextPage(): void { if (this.page < this.totalPages) this.page++; }
  average(key: 'return1D' | 'return7D' | 'return30D' | 'return90D'): number | null {
    const values = this.rows.map(row => row.stock.performance?.[key]).filter((value): value is number => value !== null && value !== undefined);
    return values.length ? values.reduce((sum, value) => sum + value, 0) / values.length : null;
  }
  get averageItems(): Array<{ label: string; value: number | null }> {
    return [
      { label: '1D', value: this.average('return1D') },
      { label: '7D', value: this.average('return7D') },
      { label: '30D', value: this.average('return30D') },
      { label: '90D', value: this.average('return90D') }
    ];
  }
  chartWidth(value: number | null): number {
    const max = Math.max(...this.averageItems.map(item => Math.abs(item.value ?? 0)), 1);
    return value === null ? 0 : Math.min(Math.abs(value) / max * 46, 46);
  }
  pct(value: number | null | undefined): string { return value === null || value === undefined ? '—' : `${value > 0 ? '+' : ''}${value.toFixed(2)}%`; }
  tone(value: number | null | undefined): string { return value === null || value === undefined || value === 0 ? '' : value > 0 ? 'gain' : 'loss'; }
  dateLabel(value: string): string { return new Date(value).toLocaleDateString('en-IN', { day: '2-digit', month: 'short', year: 'numeric' }); }
}
