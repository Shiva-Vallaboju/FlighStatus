# Evidence

This folder contains captured proof that the Flight Status solution builds, passes its tests, and
behaves per [spec.md](../spec.md) and the challenge brief.

Captured on **2026-06-14** against the committed implementation.

## Files

| File | What it proves | Dimension |
|------|----------------|-----------|
| [01-dotnet-test.txt](01-dotnet-test.txt) | Full `dotnet test` console output — **31 passed, 0 failed** | Test |
| [test-results.trx](test-results.trx) | Machine-readable VSTest result file (open in VS / CI) | Test |
| [02-test-list.txt](02-test-list.txt) | Enumerates all 31 test cases | Test |
| [03-api-responses.json](03-api-responses.json) | Live API responses for SK100–SK999 (all unified statuses + provider selection) | Develop / Operate |
| [04-validation.json](04-validation.json) | 400 responses for missing flightNumber, missing date, bad date format | Develop |
| [05-api-server.log](05-api-server.log) | API server logs incl. graceful provider-failure handling (SK999) and Unknown path (SK700) | Operate |

## Test summary

```
Passed!  - Failed: 0, Passed: 31, Skipped: 0, Total: 31 - FlightStatus.Tests.dll (net8.0)
```

## Live API result matrix

| Flight | Unified status | Source (winning provider) | Demonstrates |
|--------|----------------|---------------------------|--------------|
| SK100  | OnTime    | QuickFlight | both respond → later `lastUpdatedUtc` wins |
| SK200  | Delayed   | AeroTrack   | 15-min rule + detail fields (gate/terminal/delay reason) |
| SK300  | Cancelled | QuickFlight | cancelled vocabulary, later timestamp wins |
| SK400  | Diverted  | AeroTrack   | diverted vocabulary, later timestamp wins |
| SK500  | OnTime    | AeroTrack   | AeroTrack only responds |
| SK600  | OnTime    | QuickFlight | QuickFlight only responds |
| SK700  | Unknown   | (null)      | neither responds → Unknown + message |
| SK999  | OnTime    | QuickFlight | AeroTrack throws → failure logged, QuickFlight used |

## Validation matrix

| Case | HTTP |
|------|------|
| missing flightNumber | 400 |
| missing date | 400 |
| bad date format (`14-06-2026`) | 400 |

## How to regenerate

```powershell
# from submissions/FlighStatus/UseCase
dotnet test FlightStatus.sln -c Debug --logger "trx;LogFileName=test-results.trx" --results-directory evidence

# start the API in another terminal, then:
pwsh -NoProfile -File evidence/capture-api.ps1
```
