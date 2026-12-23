# Proposal

Closes #2732, a Bug.

## Why

The benchmark drives the three apps through the same gestures before it measures anything, and reads each page once its
DOM has not changed for 250 ms. Nothing changes in the DOM while a call to the server is in flight, so a form answered
later than that was read without its confirmation. The Benchmarks run of v0.3.0-preview.2 failed that way: the harness
said that the apps behave differently, and what had happened is that one call took three seconds. Its files held neither
the browser's console nor the request that was refused, so finding the cause took the app's own log.

## What Changes

- **A step is read once the page waits for no answer**, and has changed nothing for the 250 ms after it. What counts as
  a call is the same in the three apps: an HTTP request, and a call of a Blazor Server circuit, which crosses its
  WebSocket.
- **A call without an answer fails its step by name**, after 20 seconds, with the request's address and how long the page
  waited. It is no difference in behaviour, and neither are the steps that were not driven because of it. So does a
  control that is not there, which ended the run with a stack trace and no `parity.json`.
- **`parity.json` holds what each browser said**: its console, what the page threw, and every request that failed or was
  answered with an error, each under the step it happened in. A run that fails says the requests on its own output too.
- **The check has tests of its own**, over a real browser, a real server and a real circuit, whose answers come late,
  never, or as a refusal.

## Impact

- `benchmarks/harness/`: `PageCalls` and `CircuitCalls` are new, and `BenchBoardPage`, `ParityCheck`, `ParityComparison`
  and `ParityResult` change. No measurement changes: what follows a page's calls is attached by the check alone.
- `openspec/specs/benchmarks`
- Nothing an app or a reader of the report meets: `REPORT.md` and `REPORT.json` keep their shape.
