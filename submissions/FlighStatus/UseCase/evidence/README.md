# Evidence

Captured proof (as **images**) that the Flight Status solution builds, passes its tests, and behaves
per [spec.md](../spec.md) and the challenge brief. Captured on **2026-06-14** against the committed
implementation.

## Images

### 1. Test results — 31 passed, 0 failed
![dotnet test results](images/01-dotnet-test.png)

### 2. Test cases (31 total)
![test case list](images/02-test-list.png)

### 3. Live API responses — `GET /flights/status`
![live API responses](images/03-api-responses.png)

### 4. Input validation — 400 Bad Request
![input validation](images/04-validation.png)

### 5. Server log — graceful failure & provider selection (Operate)
![server log](images/05-api-server-log.png)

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

# start the API in another terminal, then capture live responses + logs:
pwsh -NoProfile -File evidence/capture-api.ps1

# render the captured outputs to PNG images:
powershell -NoProfile -ExecutionPolicy Bypass -File evidence/render-evidence-images.ps1
```
