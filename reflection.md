# Reflection

A short, honest review of the build against the eight evaluation dimensions, the issues found during
self-review, and what I would change with more time. This section will be updated with the agentic
evaluator's specific remarks after the first scoring pass.

## Self-review against the eight dimensions

| Dimension | Self-assessment | Notes |
|-----------|-----------------|-------|
| Analyze   | Assumptions written in `spec.md` section 2 **before** any code. |
| Architect | `IFlightStatusProvider` abstraction, DI-registered; endpoint depends only on the aggregator interface. |
| Design    | Data model and interfaces defined in `spec.md`, committed in the first commit before implementation. |
| Develop   | Builds and runs; endpoint implements the spec including validation and the `Unknown` path. |
| Test      | Normalisation boundary, provider vocabulary, selection logic, graceful failure, and endpoint 400/200 are covered by xUnit. |
| Deploy    | Clean-clone steps for API, tests, and UI are in the README; ports and proxy are documented. |
| Operate   | Per-provider failures are caught and logged; meaningful information logs on lookup and selection. |
| Document  | README, spec.md, prompts.md, and this file are present; assumptions captured. |

## Issues caught during self-review (and fixed)

1. **Inline magic number.** The 15-minute threshold was first written inline inside the provider.
   Extracted to `StatusNormalizer.OnTimeThresholdMinutes` so it is single-sourced and unit tested.
2. **Unknown-flight semantics.** An early draft returned 404 for an unknown flight. Changed to **200 +
   `status: Unknown`** because "no provider had data" is a valid result, not a transport error. Missing
   *parameters* still correctly return 400.
3. **Delay-reason leakage.** AeroTrack always carries a delay-reason field in its raw payload; the
   normaliser now only surfaces it when the unified status is `Delayed`.
4. **Selection observability.** Adjusted stub timestamps so SK100 actually exercises the "later
   `lastUpdatedUtc` wins" rule end-to-end (QuickFlight is newer than AeroTrack), instead of both being equal.

## What I would do differently with more time

- **Resilience:** wrap each provider call in a timeout/`CancellationToken` budget and add a simple retry
  policy (e.g. Polly) so a slow provider cannot delay the whole request.
- **Parallel fan-out:** call providers concurrently with `Task.WhenAll` instead of sequentially; the
  current loop is clear but not parallel.
- **Frontend tests:** add a couple of component tests (form validation, colour mapping) — omitted here
  to keep the UI lean, since the brief weights backend tests.
- **Configuration:** move the AeroTrack/QuickFlight stub data to a JSON fixture file so non-developers
  can extend the deterministic dataset without touching code.
- **Observability:** add structured request logging / correlation IDs and a `/health` endpoint suitable
  for a real deployment.

## Evaluator feedback (to be completed after scoring)

> _Placeholder — record each flagged item, the fix applied, and the resulting status here after the
> agentic evaluator returns remarks._
