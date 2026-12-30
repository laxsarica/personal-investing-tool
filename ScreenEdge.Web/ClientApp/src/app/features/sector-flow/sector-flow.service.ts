import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface SectorFlowRow { sector: string; netEquityFlowCr: number; equityAucCr: number; }
export interface SectorFlowPeriod { reportDate: string; periodLabel: string; sourceUrl: string; rows: SectorFlowRow[]; }
export interface SectorFlowResponse {
  retrievedAtUtc: string;
  lastImportedAtUtc: string | null;
  sourceName: string;
  unit: string;
  periods: SectorFlowPeriod[];
}
export interface SectorFlowSyncSummary {
  reportCount: number; rowCount: number; firstReportDate: string; lastReportDate: string; importedAtUtc: string;
}

@Injectable({ providedIn: 'root' })
export class SectorFlowService {
  constructor(private http: HttpClient) {}
  getPeriods(): Observable<SectorFlowResponse> { return this.http.get<SectorFlowResponse>('/api/sector-flow'); }
  syncLast12Months(): Observable<SectorFlowSyncSummary> {
    return this.http.post<SectorFlowSyncSummary>('/api/sector-flow/sync', {});
  }
}
