# BenchBoard report

> Written by the harness (`benchmarks/harness`) from a run's raw JSON, and never by hand. The method and its fairness rules are in [README.md](README.md).

## This run

|  |  |
|---|---|
| Run | 20261212-193053-62f1faf7 |
| Date | 2026-12-12 19:30 UTC |
| eQuantic.UI commit | 62f1faf7f320adebfe61d569d54235bd5e36f57c |
| Release | not a release tag |
| Mode | main run |
| Rounds | 16 (the first is the warm-up, kept and not counted), 3 with interactions and memory |
| Seed | 20260101 |
| Machine | GitHub-hosted runner (Linux X64): AMD EPYC 9V74 80-Core Processor, 4 cores, 15 GB, Ubuntu 26.04.1 LTS |
| Environment | [ENVIRONMENT.md](ENVIRONMENT.md) |

## The headline

|  | Total bytes to interactive on `/` (cold) | Time to the first working click on `/` | First paint (FCP) on `/` |
|---|---|---|---|
| eQuantic.UI | 326.7 KB | 2,243 ms | 300 ms |
| Blazor Server | 148.8 KB | 1,736 ms | 392 ms |
| Blazor WebAssembly | 2,209.7 KB | 14,415 ms | 396 ms |

## Parity

The three apps are driven through the same gestures by the same ids before anything is measured, and the run fails if the DOM they leave differs at any step.

| Check | Result |
|---|---|
| Steps compared | 35 |
| Differences | 0 |
| Outcome | passed |

## Bytes on the wire until the first working click

The total page, always: every response the browser downloaded (headers included, compressed as each server sent it) plus the frames of a WebSocket circuit, until the first click that worked. Median over the counted rounds, on a weak 4G.

| Framework | `/` cold | `/` warm | `/grid` cold | `/grid` warm | `/form` cold | `/form` warm |
|---|---|---|---|---|---|---|
| eQuantic.UI | 326.7 KB | 326.5 KB | 1,503.5 KB | 1,503.4 KB | 257.8 KB | 257.6 KB |
| Blazor Server | 148.8 KB | 148.1 KB | 1,407.3 KB | 1,406.6 KB | 71.3 KB | 70.9 KB |
| Blazor WebAssembly | 2,209.7 KB | 2,209.3 KB | 2,507.0 KB | 2,506.7 KB | 2,187.7 KB | 2,187.4 KB |

Warm is a second load in the same browser. Chromium stores nothing it loaded over a certificate it was told to ignore, and the proxy's is a local one, so in this setup a warm load downloads what a cold one did: the column is kept, and a reader must not take it for a cache hit.

KB is 1,024 bytes. What each server said in `Content-Encoding`, as the number of responses of a cold load of each route:

| Framework | `/` | `/grid` | `/form` | Protocol |
|---|---|---|---|---|
| eQuantic.UI | br 21, none 1 | br 26, none 1 | br 24, none 1 | h2 |
| Blazor Server | br 4, none 3 | br 4, none 3 | br 4, none 3 | h2 |
| Blazor WebAssembly | br 42, gzip 1, none 1 | br 42, gzip 1, none 1 | br 42, gzip 1, none 1 | h2 |

## Time to the first working click, FCP and LCP

From the start of the navigation, on a cold load under a weak 4G (1.6 Mbps down, 750 Kbps up, 150 ms RTT and a 4x slower CPU). The first working click is the first click whose result the harness sees in the DOM. Median, then p95.

| Framework | Route | First working click | p95 | FCP | LCP | Warm: first working click |
|---|---|---|---|---|---|---|
| eQuantic.UI | `/` | 2,243 ms | 2,284 ms | 300 ms | 300 ms | 2,177 ms |
| eQuantic.UI | `/grid` | 10,624 ms | 10,737 ms | 300 ms | 300 ms | 9,844 ms |
| eQuantic.UI | `/form` | 1,798 ms | 1,826 ms | 300 ms | 300 ms | 1,773 ms |
| Blazor Server | `/` | 1,736 ms | 1,752 ms | 392 ms | 392 ms | 1,722 ms |
| Blazor Server | `/grid` | 9,184 ms | 9,318 ms | 440 ms | 440 ms | 9,177 ms |
| Blazor Server | `/form` | 1,310 ms | 1,323 ms | 372 ms | 372 ms | 1,309 ms |
| Blazor WebAssembly | `/` | 14,415 ms | 14,591 ms | 396 ms | 396 ms | 14,447 ms |
| Blazor WebAssembly | `/grid` | 17,405 ms | 17,925 ms | 444 ms | 444 ms | 17,481 ms |
| Blazor WebAssembly | `/form` | 14,269 ms | 14,475 ms | 384 ms | 384 ms | 14,218 ms |

## Click latency after load

From the action to the paint of its result, inside the page, over the repetitions of every counted round (a few more are thrown away first). Median / p95. The browser's network emulation shapes HTTP and does not shape a WebSocket (measured: Blazor Server's toggle on the weak 4G took about three times its unthrottled time, from the 4x CPU slowdown, and nothing like the 150 ms round trip), so the weak 4G column understates what Blazor Server's circuit costs on a real mobile network. It is a limitation of this method, stated here and not corrected for.

Profile `weak-4g`:

| Gesture | eQuantic.UI | Blazor Server | Blazor WebAssembly |
|---|---|---|---|
| toggle | 26 ms / 37 ms | 48 ms / 50 ms | 18 ms / 40 ms |
| filter typing | 26 ms / 32 ms | 65 ms / 66 ms | 16 ms / 25 ms |
| route change | 1,571 ms / 1,684 ms | 4,915 ms / 5,000 ms | 661 ms / 791 ms |
| sort 1,000 rows | 828 ms / 979 ms | 1,009 ms / 1,112 ms | 467 ms / 612 ms |
| inline edit | 513 ms / 598 ms | 2,044 ms / 2,090 ms | 274 ms / 330 ms |
| form submit | 177 ms / 186 ms | 17 ms / 25 ms | 184 ms / 197 ms |

Profile `unthrottled`:

| Gesture | eQuantic.UI | Blazor Server | Blazor WebAssembly |
|---|---|---|---|
| toggle | 16 ms / 16 ms | 16 ms / 16 ms | 16 ms / 18 ms |
| filter typing | 16 ms / 16 ms | 16 ms / 16 ms | 16 ms / 16 ms |
| route change | 304 ms / 349 ms | 181 ms / 203 ms | 132 ms / 171 ms |
| sort 1,000 rows | 182 ms / 227 ms | 104 ms / 126 ms | 105 ms / 148 ms |
| inline edit | 109 ms / 150 ms | 57 ms / 70 ms | 61 ms / 76 ms |
| form submit | 16 ms / 16 ms | 16 ms / 16 ms | 16 ms / 16 ms |

## Memory

The browser's JS heap after a garbage collection. A WebAssembly app keeps its own memory in an ArrayBuffer that the JS heap does not count, so for Blazor WebAssembly the figure is only what the JavaScript side holds, and it understates the page.

| Browser heap | eQuantic.UI | Blazor Server | Blazor WebAssembly |
|---|---|---|---|
| after loading / | 4.1 MB | 2.0 MB | 3.8 MB |
| after loading /grid | 16.7 MB | 4.6 MB | 6.5 MB |
| after loading /form | 3.2 MB | 1.9 MB | 3.6 MB |
| after 10 rounds of navigating the three routes | 5.2 MB | 2.2 MB | 4.3 MB |

The server process's resident memory per connected session: what it grew by with that many browsers connected, divided by their number. All three are measured, not only the one that keeps its components on the server. It is resident memory, which includes what the garbage collector has freed and not yet returned, so a small count can read as nothing or even as a negative growth.

| Sessions | eQuantic.UI | Blazor Server | Blazor WebAssembly |
|---|---|---|---|
| 1 | 16,044 KB | 11,896 KB | 9,968 KB |
| 10 | 3,206 KB | 3,343 KB | 1,590 KB |
| 50 | 846 KB | 1,642 KB | 773 KB |

## Context

The published artifact is the publish folder as a package consumer's would be: eQuantic.UI's app builds against this repository's projects, and its publish leaves out their documentation files and symbols, as a publish from the packages does. The lines of code count the same BenchBoard files in all three: the three pages, the layout, the startup (`Program.cs`, and the browser's too for WebAssembly) and the stylesheet where the visual target is written apart from the pages. They leave out the template's scaffolding the contract asks for none of (Blazor's reconnect modal, error and not-found pages, root component and router) and the data all three share.

| Framework | Published artifact | Lines of code (`cloc`) | Clean build | Works offline after load | Rounds counted | Failed rounds | Failed loads |
|---|---|---|---|---|---|---|---|
| eQuantic.UI | 9.8 MB | 295 | 34 s | yes | 15 | 0 | 0 |
| Blazor Server | 0.8 MB | 254 | 4 s | no | 15 | 0 | 0 |
| Blazor WebAssembly | 23.5 MB | 271 | 21 s | yes | 15 | 0 | 0 |

## Screenshots

The three apps share one visual target. Each route as each app drew it:

| Route | eQuantic.UI | Blazor Server | Blazor WebAssembly |
|---|---|---|---|
| `/` | ![eQuantic.UI /](screenshots/equantic-ui-items.png) | ![Blazor Server /](screenshots/blazor-server-items.png) | ![Blazor WebAssembly /](screenshots/blazor-webassembly-items.png) |
| `/grid` | ![eQuantic.UI /grid](screenshots/equantic-ui-grid.png) | ![Blazor Server /grid](screenshots/blazor-server-grid.png) | ![Blazor WebAssembly /grid](screenshots/blazor-webassembly-grid.png) |
| `/form` | ![eQuantic.UI /form](screenshots/equantic-ui-form.png) | ![Blazor Server /form](screenshots/blazor-server-form.png) | ![Blazor WebAssembly /form](screenshots/blazor-webassembly-form.png) |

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
| 20261212-193053-62f1faf7 | 2026-12-12 | 62f1faf7f320adebfe61d569d54235bd5e36f57c | not a release tag | [`results/20261212-193053-62f1faf7`](results/20261212-193053-62f1faf7/) |

