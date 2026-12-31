import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SectorMappingItem, SectorMappingService, StockLookupItem } from './sector-mapping.service';

@Component({
  selector: 'app-sector-mapping',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './sector-mapping.html',
  styleUrl: './sector-mapping.css'
})
export class SectorMappingComponent implements OnInit {
  sectors: string[] = [];
  mappings: SectorMappingItem[] = [];
  stockOptions: StockLookupItem[] = [];
  sector = '';
  symbol = '';
  search = '';
  editingId: number | null = null;
  loading = true;
  saving = false;
  message = '';
  error = '';

  constructor(private service: SectorMappingService) {}

  ngOnInit(): void {
    this.load();
    this.findStocks();
  }

  load(): void {
    this.loading = true;
    this.service.getPageData().subscribe({
      next: data => {
        this.sectors = data.sectors;
        this.mappings = data.mappings;
        this.loading = false;
      },
      error: () => {
        this.error = 'Could not load sector mappings. Check the API connection and try again.';
        this.loading = false;
      }
    });
  }

  findStocks(): void {
    this.service.searchStocks(this.symbol.trim()).subscribe({
      next: options => this.stockOptions = options,
      error: () => this.stockOptions = []
    });
  }

  get filteredMappings(): SectorMappingItem[] {
    const query = this.search.trim().toLowerCase();
    return query
      ? this.mappings.filter(item => item.symbol.toLowerCase().includes(query) || item.sector.toLowerCase().includes(query))
      : this.mappings;
  }

  startEdit(item: SectorMappingItem): void {
    this.editingId = item.id;
    this.sector = item.sector;
    this.symbol = item.symbol;
    this.message = '';
    this.error = '';
    this.findStocks();
  }

  cancelEdit(): void {
    this.editingId = null;
    this.sector = '';
    this.symbol = '';
    this.message = '';
    this.error = '';
    this.findStocks();
  }

  save(): void {
    if (!this.sector || !this.symbol.trim() || this.saving) return;
    this.saving = true;
    this.message = '';
    this.error = '';
    this.service.save(this.sector, this.symbol.trim()).subscribe({
      next: () => {
        this.saving = false;
        this.message = 'Sector mapping saved.';
        this.cancelEdit();
        this.load();
      },
      error: response => {
        this.saving = false;
        this.error = response?.error?.message ?? 'Could not save this mapping.';
      }
    });
  }

  remove(item: SectorMappingItem): void {
    if (!window.confirm(`Remove ${item.symbol} from ${item.sector}?`)) return;
    this.service.delete(item.id).subscribe({
      next: () => {
        this.mappings = this.mappings.filter(mapping => mapping.id !== item.id);
        this.message = `${item.symbol} mapping removed.`;
        this.error = '';
      },
      error: () => this.error = 'Could not remove this mapping.'
    });
  }
}
