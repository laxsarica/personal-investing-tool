import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface CatalystPerformance {
  basePriceDate: string | null;
  basePrice: number | null;
  price1D: number | null;
  price7D: number | null;
  price30D: number | null;
  price90D: number | null;
  return1D: number | null;
  return7D: number | null;
  return30D: number | null;
  return90D: number | null;
  lastUpdatedAt: string | null;
}
export interface CatalystStock {
  symbol: string;
  sector: string;
  annualRevenue: number | null;
  revenuePeriod: string | null;
  orderToRevenuePercent: number | null;
  impactDescription: string | null;
  beneficiaryType: string;
  performance: CatalystPerformance | null;
}
export interface CatalystEvent {
  id: string;
  eventType: string;
  eventStage: string;
  title: string;
  description: string | null;
  announcementDate: string;
  effectiveDate: string | null;
  orderValue: number | null;
  sourceUrl: string;
  sourceType: string;
  earningsImpact: string | null;
  risks: string | null;
  createdAt: string;
  stocks: CatalystStock[];
}
export interface CatalystSearchResponse {
  totalEvents: number;
  uniqueStocks: number;
  orderEvents: number;
  page: number;
  pageSize: number;
  items: CatalystEvent[];
}

@Injectable({ providedIn: 'root' })
export class CatalystsService {
  private readonly apiUrl = '/api/catalysts';
  constructor(private http: HttpClient) {}

  search(filters: { eventType?: string; search?: string; symbol?: string; from?: string; to?: string; pageSize?: number } = {}): Observable<CatalystSearchResponse> {
    let params = new HttpParams().set('pageSize', String(filters.pageSize ?? 100));
    for (const [key, value] of Object.entries(filters)) {
      if (value !== undefined && value !== null && value !== '') params = params.set(key, String(value));
    }
    return this.http.get<CatalystSearchResponse>(this.apiUrl, { params });
  }

  getHistory(symbol: string): Observable<CatalystEvent[]> {
    return this.http.get<CatalystEvent[]>(`${this.apiUrl}/${encodeURIComponent(symbol)}/history`);
  }
}
