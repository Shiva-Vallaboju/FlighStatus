import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { FlightStatusService } from './flight-status.service';
import { FlightStatusResult } from './flight-status.models';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css'
})
export class AppComponent {
  flightNumber = '';
  date = '';

  loading = false;
  error: string | null = null;
  result: FlightStatusResult | null = null;

  constructor(private readonly service: FlightStatusService) {}

  search(): void {
    this.error = null;
    this.result = null;

    if (!this.flightNumber.trim() || !this.date) {
      this.error = 'Please enter a flight number and a date.';
      return;
    }

    this.loading = true;
    this.service.getStatus(this.flightNumber.trim(), this.date).subscribe({
      next: (res) => {
        this.result = res;
        this.loading = false;
      },
      error: (err) => {
        this.error =
          err?.error?.error ?? 'Unable to retrieve flight status. Please check the API is running and try again.';
        this.loading = false;
      }
    });
  }

  /** Maps the unified status to a colour-coded CSS class. */
  statusClass(status: string | undefined): string {
    switch (status) {
      case 'OnTime':
        return 'status--green';
      case 'Delayed':
        return 'status--amber';
      case 'Cancelled':
      case 'Diverted':
        return 'status--red';
      default:
        return 'status--grey';
    }
  }
}
