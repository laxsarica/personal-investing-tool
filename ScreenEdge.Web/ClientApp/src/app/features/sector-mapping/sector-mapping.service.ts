import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface SectorMappingItem { id: number; sector: string; symbol: string; }
export interface StockLookupItem { symbol: string; companyName: string; }
export interface SectorMappingPageData { sectors: string[]; mappings: SectorMappingItem[]; }

@Injectable({ providedIn: 'root' })
export class SectorMappingService {
  private readonly apiUrl = '/api/sector-mapping';
  constructor(private http: HttpClient) {}

  getPageData(): Observable<SectorMappingPageData> {
    return this.http.get<SectorMappingPageData>(this.apiUrl);
  }

  searchStocks(query: string): Observable<StockLookupItem[]> {
    const params = new HttpParams().set('q', query);
    return this.http.get<StockLookupItem[]>(`${this.apiUrl}/stocks`, { params });
  }

  save(sector: string, symbol: string): Observable<SectorMappingItem> {
    return this.http.put<SectorMappingItem>(this.apiUrl, { sector, symbol });
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }
}
