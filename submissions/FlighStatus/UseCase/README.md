# SkyRoute — Flight Status

A full-stack implementation of the SkyRoute **Flight Status** lookup feature. A support agent enters a
flight number and a date; the system queries two stubbed flight-data providers, normalises their
different responses into a single unified status model, picks the best result, and displays it.

- **Backend:** .NET 8 Minimal API (`FlightStatus.Api`)
- **Tests:** xUnit (`FlightStatus.Tests`)
- **Frontend:** Angular 17 standalone (`flight-status-ui`)

> The design was written **first** in [spec.md](spec.md) and committed before any implementation.
> AI-assistance details are in [prompts.md](prompts.md); a self-review is in [reflection.md](reflection.md).

---

## Architecture at a glance

```
GET /flights/status?flightNumber=SK100&date=2026-06-14
        │
        ▼
  Minimal API endpoint  ──►  IFlightStatusAggregator
   (validation only)             │
                                 ├─► IFlightStatusProvider  ► AeroTrackProvider  (verbose stub)
                                 └─► IFlightStatusProvider  ► QuickFlightProvider (minimal stub)
                                 │
                                 ▼
                     selection: latest lastUpdatedUtc wins
                                 │
                                 ▼
                        FlightStatusResult (unified)
```

Key decisions:

- **Provider abstraction.** `IFlightStatusProvider` is the only type the endpoint/aggregator know about.
  Both stubs are registered against it via DI. Adding a third provider is a single line in `Program.cs`.
- **Normalisation lives inside each provider.** Each provider owns the knowledge of its own raw shape
  and vocabulary and returns a normalised `ProviderFlightStatus`. The aggregator never sees raw DTOs.
- **One delay rule, one constant.** The 15-minute threshold lives in `StatusNormalizer` and is unit
  tested at the boundary (15 → OnTime, 16 → Delayed).
- **Graceful degradation.** The aggregator catches and logs per-provider failures so one failing
  provider can never fail the whole request.

See [spec.md](spec.md) for the full data model, vocabulary mappings, and selection rules.

---

## Project structure

```
UseCase/
├── README.md                 # this file
├── spec.md                   # data model & interfaces (committed first)
├── prompts.md                # AI prompts used, with accept/reject notes
├── reflection.md             # self-review and what I'd do differently
├── FlightStatus.sln          # solution tying the two .NET projects together
├── FlightStatus.Api/         # .NET 8 Minimal API
│   ├── Program.cs            # DI, CORS, validation, endpoint
│   ├── Models/               # UnifiedFlightStatus, ProviderFlightStatus, FlightStatusResult
│   ├── Normalization/        # StatusNormalizer (15-minute rule)
│   ├── Providers/            # IFlightStatusProvider + AeroTrack & QuickFlight stubs
│   └── Services/             # FlightStatusAggregator (selection + failure handling)
├── FlightStatus.Tests/       # xUnit: normalisation, providers, aggregator, endpoint
└── flight-status-ui/         # Angular 17 standalone app
```

---

## Prerequisites

| Tool        | Version            | Notes |
|-------------|--------------------|-------|
| .NET SDK    | 8.0                | https://dotnet.microsoft.com/download |
| Node.js     | 18.19+ or 20.x     | required by Angular 17 |
| npm         | bundled with Node  | |

---

## Run the backend

From `UseCase/`:

```bash
cd FlightStatus.Api
dotnet restore
dotnet run
```

The API listens on **http://localhost:5080**.

- Swagger UI (Development): http://localhost:5080/swagger
- Example: http://localhost:5080/flights/status?flightNumber=SK100&date=2026-06-14

## Run the tests

From `UseCase/`:

```bash
dotnet test
```

This runs the normalisation, provider, aggregator, and endpoint (HTTP) tests.

## Run the frontend

From `UseCase/flight-status-ui/`:

```bash
npm install
npm start
```

The dev server runs on **http://localhost:4200** and proxies `/flights/*` to the API on port 5080
(see `proxy.conf.json`). Start the backend first, then the frontend.

---

## API contract

```
GET /flights/status?flightNumber={code}&date={yyyy-MM-dd}
```

| Condition                          | HTTP | Body |
|------------------------------------|------|------|
| `flightNumber` missing/blank       | 400  | `{ "error": "flightNumber is required." }` |
| `date` missing/blank               | 400  | `{ "error": "date is required." }` |
| `date` not `yyyy-MM-dd`            | 400  | `{ "error": "date must be in the format yyyy-MM-dd." }` |
| valid request                      | 200  | `FlightStatusResult` |

A valid request always returns **200**, even when the unified status is `Unknown` (no provider had
data) — that is a business outcome, not a transport error.

### Deterministic test flights

| Flight  | Result      | Demonstrates |
|---------|-------------|--------------|
| `SK100` | OnTime      | both respond → later `lastUpdatedUtc` wins (QuickFlight) |
| `SK200` | Delayed     | AeroTrack detail fields (gate, terminal, delay reason) |
| `SK300` | Cancelled   | cancelled vocabulary mapping |
| `SK400` | Diverted    | diverted vocabulary mapping |
| `SK500` | OnTime      | AeroTrack only responds |
| `SK600` | OnTime      | QuickFlight only responds |
| `SK700` | Unknown     | neither responds → `Unknown`, `source: null` |
| `SK999` | OnTime      | AeroTrack throws → failure logged, QuickFlight used |

---

## Status normalisation

| Unified     | AeroTrack `Operational_State`                  | QuickFlight `state` |
|-------------|------------------------------------------------|---------------------|
| `OnTime`    | active + within 15 min of schedule             | `OK`, `ON_TIME`     |
| `Delayed`   | active + beyond 15 min on departure or arrival | `LATE`, `DELAYED`   |
| `Cancelled` | `CANCELLED`                                    | `CXL`, `CANCELLED`  |
| `Diverted`  | `DIVERTED`                                      | `DIV`, `DIVERTED`   |
| `Unknown`   | unrecognised / empty                            | unrecognised / empty |

---

## Assumptions

The full list is in [spec.md](spec.md) section 2. Highlights:

- Stubs are deterministic; no real APIs or secrets are used.
- "Within 15 minutes" is inclusive (15 → OnTime, 16 → Delayed).
- Only AeroTrack provides actual times, so only it computes a time-based delay; QuickFlight trusts its
  reported status word.
- A provider that throws, times out, or returns null counts as "did not respond".
- An unknown flight is a valid 200 response with `status: Unknown`, not an error.

---

## Copilot usage

GitHub Copilot was used throughout for scaffolding, code generation, tests, and documentation.
Every significant prompt, plus what was accepted or rejected, is recorded in [prompts.md](prompts.md).
Code comments reference the relevant `spec.md` sections so the design ↔ code link is explicit.
