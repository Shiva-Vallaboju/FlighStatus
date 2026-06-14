# AI Prompts Log

This file captures the significant prompts used while building the solution with GitHub Copilot, and
notes on what was **accepted**, **modified**, or **rejected**. Prompts are paraphrased and grouped by
phase. The guiding principle: design first, then let AI accelerate the mechanical work, and review
every generated artefact against [spec.md](spec.md).

---

## 1. Analysis & spec (design first)

**Prompt:** "Given the Flight Status brief, list the assumptions I need to make explicit before coding —
the 15-minute boundary, provider failure semantics, what 'no data' returns, timestamp handling, date
format."

- **Accepted:** the assumption list, which became `spec.md` section 2.
- **Modified:** clarified that "within 15 minutes" is *inclusive* and that an unknown flight is a 200
  with `Unknown`, not a 4xx. The model initially leaned toward returning 404 for unknown flights —
  **rejected** that because "no data" is a valid business outcome.

**Prompt:** "Draft a data model: a unified status enum, a per-provider normalised record, and the final
result returned to the client. Keep provider-only fields nullable."

- **Accepted:** the three-type model (`UnifiedFlightStatus`, `ProviderFlightStatus`, `FlightStatusResult`).
- **Modified:** added `Source` and `Message` to the result so the `Unknown` case is self-describing.

---

## 2. Architecture & backend

**Prompt:** "Create an `IFlightStatusProvider` abstraction returning a normalised result or null, with
two stub implementations (AeroTrack verbose, QuickFlight minimal), registered via DI. The endpoint must
not reference concrete provider types."

- **Accepted:** the interface and DI registration against the abstraction.
- **Modified:** moved status mapping *into* each provider (rather than a shared mapper that switched on
  provider name) so provider-specific vocabulary stays encapsulated.

**Prompt:** "Write a `StatusNormalizer` with a single 15-minute threshold constant and a
`ClassifyByDelay` method that uses the worst of departure/arrival delay."

- **Accepted:** the helper and the constant.
- **Rejected:** an early suggestion to hardcode `15` inline in the provider — replaced with the shared
  constant so the rule is testable and DRY.

**Prompt:** "Write the aggregator: call all providers, catch and log individual failures, pick the
result with the latest `lastUpdatedUtc`, return `Unknown` when none respond."

- **Accepted:** the try/catch-per-provider loop and `OrderByDescending(lastUpdatedUtc)` selection.

**Prompt:** "Write the Minimal API `Program.cs`: validate flightNumber/date (400 if missing or bad
format), enum-as-string JSON, CORS for the Angular dev server, Swagger in Development."

- **Accepted:** validation order, `DateOnly.TryParseExact`, CORS policy, `JsonStringEnumConverter`.
- **Modified:** added `public partial class Program;` so the test project can use `WebApplicationFactory`.

---

## 3. Stub data

**Prompt:** "Produce deterministic stub fixtures for SK100–SK700 plus SK999 (AeroTrack throws), with
different `lastUpdatedUtc` values so the selection rule is observable."

- **Accepted:** the fixture set documented in `spec.md` section 8.
- **Modified:** tuned SK100 so QuickFlight's timestamp is later than AeroTrack's, making the
  "later wins" rule visible end-to-end.

---

## 4. Tests

**Prompt:** "Write xUnit tests covering: 15-minute boundary, each provider's vocabulary mapping,
aggregator selection (later wins / one responds / none respond), a throwing provider being skipped, and
endpoint validation returning 400 / 200 via WebApplicationFactory."

- **Accepted:** all test classes.
- **Modified:** added a boundary test for *exactly* 15 minutes and an "all providers throw → Unknown"
  case that the first draft missed.

---

## 5. Frontend (Angular)

**Prompt:** "Create an Angular 17 standalone app: a search form (flight number + date picker), a
colour-coded result card (green/amber/red/grey), AeroTrack-only fields shown only when present, and an
error state. Proxy `/flights` to the API."

- **Accepted:** the standalone component, service, models, proxy config, and colour mapping.
- **Modified:** moved colour selection into a `statusClass()` method instead of inline template logic;
  used `*ngIf` per optional field so absent AeroTrack fields are hidden rather than blank.

---

## 6. Documentation

**Prompt:** "Write a README with architecture overview, run instructions for API/tests/UI, the HTTP
contract, the deterministic flight table, normalisation table, and assumptions."

- **Accepted:** the structure of this README.
- **Modified:** added the per-flight demonstration table and cross-links to `spec.md`.

---

## Review discipline

- Every generated file was read and checked against `spec.md` before being committed.
- Generated code comments were kept only where they add intent (e.g. why a field is provider-only);
  redundant comments were removed.
- No secrets, real APIs, or non-deterministic data were introduced (ground rules).
