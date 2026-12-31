# BenchBoard report

> Written by the harness (`benchmarks/harness`) from a run's raw JSON, and never by hand. The method and its fairness rules are in [README.md](README.md).

## This run

|  |  |
|---|---|
| Run | 20261231-032802-ffd7473f |
| Date | 2026-12-31 03:28 UTC |
| eQuantic.UI commit | ffd7473ff3ee91b21c7b34027f8399b8a14ed4f6 |
| Release | not a release tag |
| Mode | main run |
| Rounds | 16 (the first is the warm-up, kept and not counted), 3 with interactions and memory |
| Seed | 20260101 |
| Machine | GitHub-hosted runner (Linux X64): AMD EPYC 9V45 96-Core Processor, 4 cores, 15 GB, Ubuntu 26.04.1 LTS |
| Environment | [ENVIRONMENT.md](ENVIRONMENT.md) |

## The headline

|  | Total bytes to interactive on `/` (cold) | Time to the first working click on `/` | First paint (FCP) on `/` |
|---|---|---|---|
| eQuantic.UI | 217.4 KB | 1,888 ms | 276 ms |
| Blazor Server | 148.5 KB | 1,655 ms | 376 ms |
| Blazor WebAssembly | 2,209.8 KB | 13,503 ms | 372 ms |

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
| eQuantic.UI | 217.4 KB | 217.3 KB | 262.9 KB | 262.9 KB | 217.1 KB | 217.0 KB |
| Blazor Server | 148.5 KB | 147.7 KB | 1,407.4 KB | 1,406.9 KB | 71.3 KB | 71.8 KB |
| Blazor WebAssembly | 2,209.8 KB | 2,209.5 KB | 2,507.1 KB | 2,506.8 KB | 2,187.8 KB | 2,187.5 KB |

Warm is a second load in the same browser. Chromium stores nothing it loaded over a certificate it was told to ignore, and the proxy's is a local one, so in this setup a warm load downloads what a cold one did: the column is kept, and a reader must not take it for a cache hit.

KB is 1,024 bytes. What each server said in `Content-Encoding`, as the number of responses of a cold load of each route:

| Framework | `/` | `/grid` | `/form` | Protocol |
|---|---|---|---|---|
| eQuantic.UI | br 37 | br 43 | br 40 | h2 |
| Blazor Server | br 4, none 3 | br 4, none 3 | br 4, none 3 | h2 |
| Blazor WebAssembly | br 42, gzip 1, none 1 | br 42, gzip 1, none 1 | br 42, gzip 1, none 1 | h2 |

## Time to the first working click, FCP and LCP

From the start of the navigation, on a cold load under a weak 4G (1.6 Mbps down, 750 Kbps up, 150 ms RTT and a 4x slower CPU). The first working click is the first click whose result the harness sees in the DOM. Median, then p95.

| Framework | Route | First working click | p95 | FCP | LCP | Warm: first working click |
|---|---|---|---|---|---|---|
| eQuantic.UI | `/` | 1,888 ms | 1,917 ms | 276 ms | 276 ms | 1,826 ms |
| eQuantic.UI | `/grid` | 3,539 ms | 3,613 ms | 336 ms | 336 ms | 2,922 ms |
| eQuantic.UI | `/form` | 1,774 ms | 1,792 ms | 256 ms | 256 ms | 1,747 ms |
| Blazor Server | `/` | 1,655 ms | 1,670 ms | 376 ms | 376 ms | 1,654 ms |
| Blazor Server | `/grid` | 8,783 ms | 8,826 ms | 408 ms | 408 ms | 8,788 ms |
| Blazor Server | `/form` | 1,243 ms | 1,272 ms | 368 ms | 368 ms | 1,249 ms |
| Blazor WebAssembly | `/` | 13,503 ms | 13,543 ms | 372 ms | 372 ms | 13,481 ms |
| Blazor WebAssembly | `/grid` | 16,119 ms | 16,203 ms | 408 ms | 408 ms | 16,120 ms |
| Blazor WebAssembly | `/form` | 13,384 ms | 13,421 ms | 364 ms | 364 ms | 13,361 ms |

## Click latency after load

From the action to the paint of its result, inside the page, over the repetitions of every counted round (a few more are thrown away first). Median / p95. The browser's network emulation shapes HTTP and does not shape a WebSocket (measured: Blazor Server's toggle on the weak 4G took about three times its unthrottled time, from the 4x CPU slowdown, and nothing like the 150 ms round trip), so the weak 4G column understates what Blazor Server's circuit costs on a real mobile network. It is a limitation of this method, stated here and not corrected for.

Profile `weak-4g`:

| Gesture | eQuantic.UI | Blazor Server | Blazor WebAssembly |
|---|---|---|---|
| toggle | 21 ms / 37 ms | 46 ms / 50 ms | 16 ms / 21 ms |
| filter typing | 22 ms / 30 ms | 65 ms / 66 ms | 16 ms / 17 ms |
| route change | 945 ms / 1,047 ms | 4,727 ms / 4,768 ms | 443 ms / 565 ms |
| sort 1,000 rows | 554 ms / 770 ms | 1,011 ms / 1,100 ms | 338 ms / 459 ms |
| inline edit | 164 ms / 206 ms | 1,988 ms / 2,019 ms | 197 ms / 246 ms |
| form submit | 170 ms / 180 ms | 16 ms / 23 ms | 176 ms / 185 ms |

Profile `unthrottled`:

| Gesture | eQuantic.UI | Blazor Server | Blazor WebAssembly |
|---|---|---|---|
| toggle | 16 ms / 16 ms | 16 ms / 16 ms | 16 ms / 17 ms |
| filter typing | 16 ms / 16 ms | 16 ms / 16 ms | 16 ms / 17 ms |
| route change | 248 ms / 277 ms | 135 ms / 153 ms | 103 ms / 138 ms |
| sort 1,000 rows | 127 ms / 192 ms | 80 ms / 99 ms | 82 ms / 116 ms |
| inline edit | 36 ms / 53 ms | 43 ms / 57 ms | 45 ms / 54 ms |
| form submit | 16 ms / 16 ms | 16 ms / 16 ms | 16 ms / 16 ms |

## Memory

The browser's JS heap after a garbage collection. A WebAssembly app keeps its own memory in an ArrayBuffer that the JS heap does not count, so for Blazor WebAssembly the figure is only what the JavaScript side holds, and it understates the page.

| Browser heap | eQuantic.UI | Blazor Server | Blazor WebAssembly |
|---|---|---|---|
| after loading / | 5.0 MB | 2.0 MB | 3.8 MB |
| after loading /grid | 20.1 MB | 4.6 MB | 6.5 MB |
| after loading /form | 3.9 MB | 1.9 MB | 3.6 MB |
| after 10 rounds of navigating the three routes | 7.4 MB | 2.2 MB | 4.3 MB |

The server process's resident memory per connected session: what it grew by with that many browsers connected, divided by their number. All three are measured, not only the one that keeps its components on the server. It is resident memory, which includes what the garbage collector has freed and not yet returned, so a small count can read as nothing or even as a negative growth.

| Sessions | eQuantic.UI | Blazor Server | Blazor WebAssembly |
|---|---|---|---|
| 1 | 14,388 KB | 11,912 KB | 7,384 KB |
| 10 | 4,341 KB | 3,142 KB | 1,487 KB |
| 50 | 919 KB | 1,622 KB | 669 KB |

## Context

The published artifact is the publish folder as a package consumer's would be: eQuantic.UI's app builds against this repository's projects, and its publish leaves out their documentation files and symbols, as a publish from the packages does. The lines of code count the same BenchBoard files in all three: the three pages, the layout, the startup (`Program.cs`, and the browser's too for WebAssembly) and the stylesheet where the visual target is written apart from the pages. They leave out the template's scaffolding the contract asks for none of (Blazor's reconnect modal, error and not-found pages, root component and router) and the data all three share.

| Framework | Published artifact | Lines of code (`cloc`) | Clean build | Works offline after load | Rounds counted | Failed rounds | Failed loads |
|---|---|---|---|---|---|---|---|
| eQuantic.UI | 15.7 MB | 294 | 13 s | yes | 15 | 0 | 0 |
| Blazor Server | 0.8 MB | 254 | 3 s | no | 15 | 0 | 0 |
| Blazor WebAssembly | 23.5 MB | 271 | 15 s | yes | 15 | 0 | 0 |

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
| 20261231-032802-ffd7473f | 2026-12-31 | ffd7473ff3ee91b21c7b34027f8399b8a14ed4f6 | not a release tag | [`results/20261231-032802-ffd7473f`](results/20261231-032802-ffd7473f/) |
| 20261226-195513-d1c773b2 | 2026-12-26 | d1c773b2cb97320d2e21d090efb03dd9a6ce29c6 | v0.3.0-preview.3 | [`results/20261226-195513-d1c773b2`](results/20261226-195513-d1c773b2/) |
| 20261212-193053-62f1faf7 | 2026-12-12 | 62f1faf7f320adebfe61d569d54235bd5e36f57c | not a release tag | [`results/20261212-193053-62f1faf7`](results/20261212-193053-62f1faf7/) |

