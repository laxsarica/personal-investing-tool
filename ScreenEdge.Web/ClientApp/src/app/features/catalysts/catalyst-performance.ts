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
  loading = true;
  error = '';
  constructor(private service: CatalystsService) {}
  ngOnInit(): void {
    this.service.search({ pageSize: 200 }).subscribe({
      next: result => {
        this.rows = result.items.flatMap(event => event.stocks.map(stock => ({ event, stock })));
        this.loading = false;
      },
      error: () => { this.error = 'Could not load catalyst performance.'; this.loading = false; }
    });
  }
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
