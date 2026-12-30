import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface SectorFlowRow {
  sector: string;
  netEquityFlowCr: number;
  equityAucCr: number;
}

export interface SectorFlowPeriod {
  reportDate: string;
  periodLabel: string;
  sourceUrl: string;
  rows: SectorFlowRow[];
}

export interface SectorFlowResponse {
  retrievedAtUtc: string;
  sourceName: string;
  unit: string;
  periods: SectorFlowPeriod[];
}

@Injectable({ providedIn: 'root' })
export class SectorFlowService {
  constructor(private http: HttpClient) {}

  getPeriods(): Observable<SectorFlowResponse> {
    return this.http.get<SectorFlowResponse>('/api/sector-flow');
  }
}
