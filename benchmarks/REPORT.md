# BenchBoard report

> Written by the harness (`benchmarks/harness`) from a run's raw JSON, and never by hand. The method and its fairness rules are in [README.md](README.md).
>
> No run has been published yet: every value below is ‹pending›, and the first published run replaces each of them.

## This run

|  |  |
|---|---|
| Run | ‹pending› |
| Date | ‹pending› |
| eQuantic.UI commit | ‹pending› |
| Release | ‹pending› |
| Mode | ‹pending› |
| Rounds | ‹pending› |
| Seed | ‹pending› |
| Machine | ‹pending› |
| Environment | ‹pending› |

## The headline

|  | Total bytes to interactive on `/` (cold) | Time to the first working click on `/` |
|---|---|---|
| eQuantic.UI | ‹pending› | ‹pending› |
| Blazor Server | ‹pending› | ‹pending› |
| Blazor WebAssembly | ‹pending› | ‹pending› |

## Parity

The three apps are driven through the same gestures by the same ids before anything is measured, and the run fails if the DOM they leave differs at any step.

| Check | Result |
|---|---|
| Steps compared | ‹pending› |
| Differences | ‹pending› |
| Outcome | ‹pending› |

## Bytes on the wire until the first working click

The total page, always: every response the browser downloaded (headers included, compressed as each server sent it) plus the frames of a WebSocket circuit, until the first click that worked. Median over the counted rounds, on a weak 4G.

| Framework | `/` cold | `/` warm | `/grid` cold | `/grid` warm | `/form` cold | `/form` warm |
|---|---|---|---|---|---|---|
| eQuantic.UI | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› |
| Blazor Server | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› |
| Blazor WebAssembly | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› |

Warm is a second load in the same browser. Chromium stores nothing it loaded over a certificate it was told to ignore, and the proxy's is a local one, so in this setup a warm load downloads what a cold one did: the column is kept, and a reader must not take it for a cache hit.

KB is 1,024 bytes. What each server said in `Content-Encoding`, as the number of responses of a cold load of each route:

| Framework | `/` | `/grid` | `/form` | Protocol |
|---|---|---|---|---|
| eQuantic.UI | ‹pending› | ‹pending› | ‹pending› | ‹pending› |
| Blazor Server | ‹pending› | ‹pending› | ‹pending› | ‹pending› |
| Blazor WebAssembly | ‹pending› | ‹pending› | ‹pending› | ‹pending› |

## Time to the first working click, FCP and LCP

From the start of the navigation, on a cold load under a weak 4G (1.6 Mbps down, 750 Kbps up, 150 ms RTT and a 4x slower CPU). The first working click is the first click whose result the harness sees in the DOM. Median, then p95.

| Framework | Route | First working click | p95 | FCP | LCP | Warm: first working click |
|---|---|---|---|---|---|---|
| eQuantic.UI | `/` | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› |
| eQuantic.UI | `/grid` | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› |
| eQuantic.UI | `/form` | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› |
| Blazor Server | `/` | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› |
| Blazor Server | `/grid` | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› |
| Blazor Server | `/form` | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› |
| Blazor WebAssembly | `/` | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› |
| Blazor WebAssembly | `/grid` | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› |
| Blazor WebAssembly | `/form` | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› |

## Click latency after load

From the action to the paint of its result, inside the page, over the repetitions of every counted round (a few more are thrown away first). Median / p95. The browser's network emulation shapes HTTP and does not shape a WebSocket (measured: Blazor Server's toggle on the weak 4G took about three times its unthrottled time, from the 4x CPU slowdown, and nothing like the 150 ms round trip), so the weak 4G column understates what Blazor Server's circuit costs on a real mobile network. It is a limitation of this method, stated here and not corrected for.

Profile `weak-4g`:

| Gesture | eQuantic.UI | Blazor Server | Blazor WebAssembly |
|---|---|---|---|
| toggle | ‹pending› / ‹pending› | ‹pending› / ‹pending› | ‹pending› / ‹pending› |
| filter typing | ‹pending› / ‹pending› | ‹pending› / ‹pending› | ‹pending› / ‹pending› |
| route change | ‹pending› / ‹pending› | ‹pending› / ‹pending› | ‹pending› / ‹pending› |
| sort 1,000 rows | ‹pending› / ‹pending› | ‹pending› / ‹pending› | ‹pending› / ‹pending› |
| inline edit | ‹pending› / ‹pending› | ‹pending› / ‹pending› | ‹pending› / ‹pending› |
| form submit | ‹pending› / ‹pending› | ‹pending› / ‹pending› | ‹pending› / ‹pending› |

Profile `unthrottled`:

| Gesture | eQuantic.UI | Blazor Server | Blazor WebAssembly |
|---|---|---|---|
| toggle | ‹pending› / ‹pending› | ‹pending› / ‹pending› | ‹pending› / ‹pending› |
| filter typing | ‹pending› / ‹pending› | ‹pending› / ‹pending› | ‹pending› / ‹pending› |
| route change | ‹pending› / ‹pending› | ‹pending› / ‹pending› | ‹pending› / ‹pending› |
| sort 1,000 rows | ‹pending› / ‹pending› | ‹pending› / ‹pending› | ‹pending› / ‹pending› |
| inline edit | ‹pending› / ‹pending› | ‹pending› / ‹pending› | ‹pending› / ‹pending› |
| form submit | ‹pending› / ‹pending› | ‹pending› / ‹pending› | ‹pending› / ‹pending› |

## Memory

The browser's JS heap after a garbage collection. A WebAssembly app keeps its own memory in an ArrayBuffer that the JS heap does not count, so for Blazor WebAssembly the figure is only what the JavaScript side holds, and it understates the page.

| Browser heap | eQuantic.UI | Blazor Server | Blazor WebAssembly |
|---|---|---|---|
| after loading `/` | ‹pending› | ‹pending› | ‹pending› |
| after loading `/grid` | ‹pending› | ‹pending› | ‹pending› |
| after loading `/form` | ‹pending› | ‹pending› | ‹pending› |
| after navigating the routes | ‹pending› | ‹pending› | ‹pending› |

The server process's resident memory per connected session: what it grew by with that many browsers connected, divided by their number. All three are measured, not only the one that keeps its components on the server. It is resident memory, which includes what the garbage collector has freed and not yet returned, so a small count can read as nothing or even as a negative growth.

| Sessions | eQuantic.UI | Blazor Server | Blazor WebAssembly |
|---|---|---|---|
| 1 | ‹pending› | ‹pending› | ‹pending› |
| 10 | ‹pending› | ‹pending› | ‹pending› |
| 50 | ‹pending› | ‹pending› | ‹pending› |

## Context

The published artifact is the publish folder as a package consumer's would be: eQuantic.UI's app builds against this repository's projects, and its publish leaves out their documentation files and symbols, as a publish from the packages does. The lines of code count the same BenchBoard files in all three: the three pages, the layout, the startup (`Program.cs`, and the browser's too for WebAssembly) and the stylesheet where the visual target is written apart from the pages. They leave out the template's scaffolding the contract asks for none of (Blazor's reconnect modal, error and not-found pages, root component and router) and the data all three share.

| Framework | Published artifact | Lines of code (`cloc`) | Clean build | Works offline after load | Rounds counted | Failed rounds | Failed loads |
|---|---|---|---|---|---|---|---|
| eQuantic.UI | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› |
| Blazor Server | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› |
| Blazor WebAssembly | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› |

## Screenshots

The three apps share one visual target. Each route as each app drew it:

| Route | eQuantic.UI | Blazor Server | Blazor WebAssembly |
|---|---|---|---|
| `/` | ‹pending› | ‹pending› | ‹pending› |
| `/grid` | ‹pending› | ‹pending› | ‹pending› |
| `/form` | ‹pending› | ‹pending› | ‹pending› |

## What this does not say

- One app, three implementations of it.
- Chromium only.
- An emulated network and CPU, not a real phone on a real network.
- WebAssembly memory is measured with the caveat stated above.
- No PWA and no offline mode in the main run; the offline column says only what survives a lost connection after the page loaded.
- Blazor Server will send the fewest bytes up front and Blazor WebAssembly costs the server almost nothing per user; both are stable and supported by Microsoft, and eQuantic.UI is a development preview.

## History

| Run | Date | Commit | Release | Raw data |
|---|---|---|---|---|
| ‹pending› | ‹pending› | ‹pending› | ‹pending› | ‹pending› |

