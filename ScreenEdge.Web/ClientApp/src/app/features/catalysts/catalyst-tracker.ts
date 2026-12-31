import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CatalystEvent, CatalystsService } from './catalysts.service';

@Component({
  selector: 'app-catalyst-tracker',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './catalyst-tracker.html',
  styleUrl: './catalysts.css'
})
export class CatalystTrackerComponent implements OnInit {
  events: CatalystEvent[] = [];
  totalEvents = 0;
  uniqueStocks = 0;
  orderEvents = 0;
  page = 1;
  readonly pageSize = 50;
  search = '';
  eventType = '';
  from = '';
  to = '';
  loading = true;
  error = '';

  constructor(private service: CatalystsService) {}
  ngOnInit(): void { this.load(); }

  load(): void {
    this.loading = true;
    this.error = '';
    this.service.search({ eventType: this.eventType, search: this.search, from: this.from, to: this.to, page: this.page, pageSize: this.pageSize }).subscribe({
      next: response => {
        this.events = response.items;
        this.totalEvents = response.totalEvents;
        this.uniqueStocks = response.uniqueStocks;
        this.orderEvents = response.orderEvents;
        this.loading = false;
      },
      error: () => { this.loading = false; this.error = 'Could not load catalysts. Check the API connection and try again.'; }
    });
  }

  get totalPages(): number { return Math.max(1, Math.ceil(this.totalEvents / this.pageSize)); }
  get rangeStart(): number { return this.totalEvents ? (this.page - 1) * this.pageSize + 1 : 0; }
  get rangeEnd(): number { return Math.min(this.page * this.pageSize, this.totalEvents); }
  applyFilters(): void { this.page = 1; this.load(); }
  previousPage(): void { if (this.page > 1) { this.page--; this.load(); } }
  nextPage(): void { if (this.page < this.totalPages) { this.page++; this.load(); } }
  clearFilters(): void { this.search = ''; this.eventType = ''; this.from = ''; this.to = ''; this.page = 1; this.load(); }
  symbols(event: CatalystEvent): string { return event.stocks.map(stock => stock.symbol).join(', ') || '—'; }
  sectorsLabel(event: CatalystEvent): string { return event.stocks.map(stock => stock.sector).join(', '); }
  ratio(event: CatalystEvent): number | null { return event.stocks.find(stock => stock.orderToRevenuePercent !== null)?.orderToRevenuePercent ?? null; }
  orderCr(event: CatalystEvent): string { return event.orderValue === null ? '—' : (event.orderValue / 10000000).toLocaleString('en-IN', { maximumFractionDigits: 2 }); }
  dateLabel(value: string): string { return new Date(value).toLocaleDateString('en-IN', { day: '2-digit', month: 'short', year: 'numeric' }); }
}
