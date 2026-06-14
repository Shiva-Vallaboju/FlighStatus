import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../environments/environment';
import { FlightStatusResult } from './flight-status.models';

/** Thin client over GET /flights/status. */
@Injectable({ providedIn: 'root' })
export class FlightStatusService {
  constructor(private readonly http: HttpClient) {}

  getStatus(flightNumber: string, date: string): Observable<FlightStatusResult> {
    const params = new HttpParams().set('flightNumber', flightNumber).set('date', date);
    return this.http.get<FlightStatusResult>(`${environment.apiBaseUrl}/flights/status`, { params });
  }
}
