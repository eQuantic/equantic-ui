# Proposal

Closes #2759, a Bug of the hunt (#2736). No public or developer surface moves.

## Why

Every page of the benchmark's Blazor WebAssembly app linked `BenchBoard.BlazorWebAssembly.styles.css`, the bundle .NET
builds of an app's scoped styles. .NET's template has that link because its layout has a `.razor.css`. This app has none in
either project, so .NET builds no bundle and each load was answered 404: one request more than the app needs, in an app we
compare ourselves with, and a stylesheet in the head can hold the first paint until it is answered. The parity check wrote
the 404 down in `parity.json` and went on to measure.

## What Changes

- The WebAssembly app links no stylesheet it does not have. The Blazor Server app keeps its link: its reconnect modal has a
  scoped file, and the bundle is there.
- The parity check fails the run when a request of an app's page is refused: answered with an error, the handshake of a
  WebSocket included, or left with no answer because the connection was dropped. It names the framework, the step, the
  request and the status, once for each request, apart from the differences and from the steps that could not be read.
- A step waits for the handshake of a socket the page asked for, so a late refusal is seen.
- The parity check is a run's first, before the proxy's: a page that does not start stopped that one with no name.
- A quick run in CI keeps its `parity.json`: it writes to a folder with a dot, which the workflow's artifact left out.

## Prior art

Lighthouse reports a page's failed requests in an audit of their own (`errors-in-console`) beside its timings and does not
withhold them, since it measures pages it does not own. Here the three apps are ours, so an error is a defect of the
benchmark, and a run that has one measures nothing, as with a difference of behaviour.

## Capabilities

### Modified Capabilities

- `benchmarks`: the parity check fails on a request of an app's page that is answered with an error.

## Impact

The published numbers stay as they were measured until the next run, which measures the three apps with the fix.
