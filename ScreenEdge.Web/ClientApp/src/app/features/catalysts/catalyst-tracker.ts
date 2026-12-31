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
    this.service.search({ eventType: this.eventType, search: this.search, from: this.from, to: this.to, pageSize: 200 }).subscribe({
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

  clearFilters(): void { this.search = ''; this.eventType = ''; this.from = ''; this.to = ''; this.load(); }
  symbols(event: CatalystEvent): string { return event.stocks.map(stock => stock.symbol).join(', ') || '—'; }
  sectorsLabel(event: CatalystEvent): string { return event.stocks.map(stock => stock.sector).join(', '); }
  ratio(event: CatalystEvent): number | null { return event.stocks.find(stock => stock.orderToRevenuePercent !== null)?.orderToRevenuePercent ?? null; }
  orderCr(event: CatalystEvent): string { return event.orderValue === null ? '—' : (event.orderValue / 10000000).toLocaleString('en-IN', { maximumFractionDigits: 2 }); }
  dateLabel(value: string): string { return new Date(value).toLocaleDateString('en-IN', { day: '2-digit', month: 'short', year: 'numeric' }); }
}
