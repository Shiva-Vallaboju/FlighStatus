# Flight Status — Specification (Design First)

> This document is written **before** any implementation files. It defines the data model,
> the provider abstraction, the normalisation rules, and the provider-selection logic that the
> code must implement. It is the single source of truth for the behaviour of the feature.

## 1. Problem statement

A SkyRoute support agent enters a **flight number** and a **date**. The system queries **two**
flight data providers (AeroTrack and QuickFlight), normalises their different response shapes and
status vocabularies into **one** unified status model, picks the best result, and returns it.

## 2. Assumptions (stated before coding)

These assumptions were made where the brief was silent. They are revisited in `reflection.md`.

1. **Providers are stubbed and deterministic.** No real APIs or credentials are used. Each stub
   returns a hardcoded response for a small, known set of flight numbers and `null` (no data) for
   everything else. This is required by the ground rules.
2. **"Within 15 minutes" is inclusive.** A flight delayed by *exactly* 15 minutes is `OnTime`;
   16 minutes or more is `Delayed`. The threshold lives in one constant (`OnTimeThresholdMinutes = 15`).
3. **Delay is measured against the worst of departure and arrival.** If either the departure or the
   arrival is pushed beyond the threshold, the flight is `Delayed`.
4. **Only AeroTrack can compute a time-based delay**, because only AeroTrack returns *actual/estimated*
   times. QuickFlight returns scheduled times only, so QuickFlight relies on the status word it reports.
5. **`Cancelled` and `Diverted` take precedence over time maths.** If a provider says the flight is
   cancelled or diverted, that wins regardless of times.
6. **"Provider responded" means it returned a usable payload.** A thrown exception, a timeout, or a
   `null` payload all count as "did not respond" and are handled gracefully (logged, skipped).
7. **All timestamps are UTC.** Field names carry the `Utc` suffix. The stubs emit `DateTimeOffset`
   values in UTC.
8. **Date format is `yyyy-MM-dd`.** Any other format is a `400 Bad Request`.
9. **Flight number is treated case-insensitively and trimmed.** `sk100`, `SK100 ` → `SK100`.
10. **A request for an unknown flight is not an error.** Both stubs return no data → the API returns
    HTTP 200 with `status = Unknown` and an explanatory message. (Missing parameters are still 400.)

## 3. Unified status model

```text
enum UnifiedFlightStatus
  OnTime     // departing/arrived within 15 minutes of schedule
  Delayed    // departure or arrival pushed beyond 15 minutes
  Cancelled  // flight will not operate
  Diverted   // flight landed at a different airport
  Unknown    // provider returned no usable status
```

### 3.1 Final result returned to the client — `FlightStatusResult`

| Field                  | Type                | Always present | Notes |
|------------------------|---------------------|----------------|-------|
| `flightNumber`         | string              | yes            | Echoed, normalised (upper, trimmed) |
| `date`                 | date (`yyyy-MM-dd`) | yes            | Echoed |
| `status`               | UnifiedFlightStatus | yes            | The unified status |
| `source`               | string \| null      | yes            | Winning provider name, or `null` when none responded |
| `message`              | string              | yes            | Human-readable summary (used for the `Unknown` case) |
| `scheduledDepartureUtc`| datetime \| null    | when known     | From the winning provider |
| `scheduledArrivalUtc`  | datetime \| null    | when known     | From the winning provider |
| `actualDepartureUtc`   | datetime \| null    | AeroTrack only | Hidden by the UI when null |
| `actualArrivalUtc`     | datetime \| null    | AeroTrack only | Hidden by the UI when null |
| `terminal`             | string \| null      | AeroTrack only | Hidden by the UI when null |
| `gate`                 | string \| null      | AeroTrack only | Hidden by the UI when null |
| `delayReason`          | string \| null      | AeroTrack only | Hidden by the UI when null |
| `lastUpdatedUtc`       | datetime \| null    | when known     | Timestamp of the winning provider record |

### 3.2 Per-provider normalised result — `ProviderFlightStatus`

Each provider maps its **own** raw response into this shape. The aggregator never sees raw provider
DTOs — only `ProviderFlightStatus`. This keeps provider-specific knowledge inside each provider.

```text
ProviderFlightStatus
  provider               : string                 // "AeroTrack" | "QuickFlight"
  flightNumber           : string
  date                   : date
  status                 : UnifiedFlightStatus
  scheduledDepartureUtc  : datetime?
  scheduledArrivalUtc    : datetime?
  actualDepartureUtc     : datetime?               // AeroTrack only
  actualArrivalUtc       : datetime?               // AeroTrack only
  terminal               : string?                 // AeroTrack only
  gate                   : string?                 // AeroTrack only
  delayReason            : string?                 // AeroTrack only
  lastUpdatedUtc         : datetime                // used for provider selection
```

## 4. Provider abstraction

```csharp
public interface IFlightStatusProvider
{
    // Stable display name, e.g. "AeroTrack". Used as the result `source`.
    string ProviderName { get; }

    // Returns a normalised result, or null when the provider has no usable data for the query.
    // Implementations must not throw for "no data"; they return null. Transient/transport style
    // failures may throw and are caught by the aggregator.
    Task<ProviderFlightStatus?> GetStatusAsync(
        string flightNumber, DateOnly date, CancellationToken cancellationToken = default);
}
```

Two concrete stubs implement this interface:

- `AeroTrackProvider` — verbose payload, own field naming, includes terminal/gate/delay reason and
  actual times. Computes `OnTime`/`Delayed` from the 15-minute rule when active.
- `QuickFlightProvider` — minimal payload (status + scheduled times only). Maps its status word
  directly to the unified enum.

Both are registered with DI as `IFlightStatusProvider`. The endpoint resolves
`IEnumerable<IFlightStatusProvider>` (or the aggregator that depends on it) and **never** references a
concrete provider type.

## 5. Status vocabulary mapping

### 5.1 AeroTrack (`Operational_State` → unified)

| AeroTrack value                         | Unified    |
|-----------------------------------------|------------|
| `ON_SCHEDULE`, `ON_TIME`                | computed*  |
| `DELAYED`, `DELAYED_DEPARTURE`, `DELAYED_ARRIVAL` | computed* |
| `CANCELLED`                             | Cancelled  |
| `DIVERTED`                              | Diverted   |
| anything else / empty                   | Unknown    |

\* *computed*: for an active flight, compare scheduled vs actual/estimated times. If departure **or**
arrival is pushed beyond 15 minutes → `Delayed`, otherwise `OnTime`. This makes AeroTrack's own
"delayed" hint and the time data agree on one rule.

### 5.2 QuickFlight (`state` → unified)

QuickFlight has no actual times, so its reported word is authoritative.

| QuickFlight value         | Unified    |
|---------------------------|------------|
| `OK`, `ON_TIME`           | OnTime     |
| `LATE`, `DELAYED`         | Delayed    |
| `CANCELLED`, `CXL`        | Cancelled  |
| `DIVERTED`, `DIV`         | Diverted   |
| anything else / empty     | Unknown    |

## 6. Provider-selection logic (the aggregator)

```text
results = []
for each provider:
    try:
        r = provider.GetStatusAsync(flightNumber, date)
        if r is not null: results.add(r)
    catch ex:
        log warning "provider {name} failed", continue   // graceful degradation

if results is empty:
    return Unknown with message
        "No flight data provider returned a result for {flightNumber} on {date}."
        source = null

winner = results ordered by lastUpdatedUtc descending, take first   // prefer most recent
return FlightStatusResult built from winner, source = winner.provider
```

- **Both respond** → the record with the **later `lastUpdatedUtc`** wins.
- **One responds** → that record is used.
- **Neither responds** → `Unknown` + message, `source = null`.

## 7. HTTP contract

```
GET /flights/status?flightNumber={code}&date={yyyy-MM-dd}
```

| Condition                                   | HTTP status | Body |
|---------------------------------------------|-------------|------|
| `flightNumber` missing/blank                | 400         | `{ "error": "flightNumber is required." }` |
| `date` missing/blank                        | 400         | `{ "error": "date is required." }` |
| `date` not `yyyy-MM-dd`                      | 400         | `{ "error": "date must be in the format yyyy-MM-dd." }` |
| valid request                               | 200         | `FlightStatusResult` (JSON) |

A successful response is always 200 — even when the unified status is `Unknown` — because "no data
for this flight" is a valid business outcome, not a transport error.

## 8. Deterministic stub data (test fixtures)

| Flight  | AeroTrack                                   | QuickFlight                  | Expected unified result |
|---------|---------------------------------------------|------------------------------|-------------------------|
| `SK100` | ON_SCHEDULE, on-time times, gate/terminal   | OK                           | `OnTime` (later wins)   |
| `SK200` | DELAYED, +45m, delay reason present         | LATE                         | `Delayed`               |
| `SK300` | CANCELLED                                    | CXL                          | `Cancelled`             |
| `SK400` | DIVERTED                                     | DIV                          | `Diverted`              |
| `SK500` | ON_SCHEDULE (AeroTrack only)                | *(no data)*                  | `OnTime`, source AeroTrack |
| `SK600` | *(no data)*                                 | OK (QuickFlight only)        | `OnTime`, source QuickFlight |
| `SK700` | *(no data)*                                 | *(no data)*                  | `Unknown`, source null  |
| `SK999` | *throws* (simulated provider failure)       | OK                           | `OnTime`, source QuickFlight (failure logged) |

The two providers carry **different `lastUpdatedUtc`** values so the selection rule is observable.

## 9. Frontend behaviour (Angular)

- Search form: flight-number text input + date picker; both required.
- Result card with colour coding:
  - **green** = `OnTime`
  - **amber** = `Delayed`
  - **red** = `Cancelled` / `Diverted`
  - **grey** = `Unknown`
- AeroTrack-only fields (terminal, gate, delay reason, actual times) are rendered **only when present**.
- Error state shown when the API returns a non-2xx response or is unreachable.

## 10. Testing strategy

Unit tests (xUnit) must cover, at minimum:

1. **Normalisation** — every vocabulary value for both providers maps to the correct unified status.
2. **15-minute boundary** — 15 minutes → `OnTime`, 16 minutes → `Delayed`.
3. **Selection** — both respond → later timestamp wins; one responds → it is used; none → `Unknown`.
4. **Graceful failure** — a throwing provider is skipped and the other provider's result is used.
5. **Validation** — missing `flightNumber`/`date` and bad date format return `400`.
