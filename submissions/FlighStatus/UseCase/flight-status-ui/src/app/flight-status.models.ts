/** Unified status vocabulary returned by the API (mirrors the backend enum). */
export type UnifiedFlightStatus = 'OnTime' | 'Delayed' | 'Cancelled' | 'Diverted' | 'Unknown';

/** Shape of the API's FlightStatusResult response. */
export interface FlightStatusResult {
  flightNumber: string;
  date: string;
  status: UnifiedFlightStatus;
  source: string | null;
  message: string;
  scheduledDepartureUtc?: string | null;
  scheduledArrivalUtc?: string | null;
  actualDepartureUtc?: string | null;
  actualArrivalUtc?: string | null;
  terminal?: string | null;
  gate?: string | null;
  delayReason?: string | null;
  lastUpdatedUtc?: string | null;
}
