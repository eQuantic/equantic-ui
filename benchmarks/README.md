# eQuantic.UI benchmarks

The same app in three execution models, measured in the open:

- **eQuantic.UI**: components written once in C# and compiled to JavaScript on the web, with SSR and hydration. The app runs locally after load. It is a development preview.
- **Blazor Web App, Interactive Server**: components run on the server, and the UI is driven over a SignalR circuit.
- **Blazor Web App, Interactive WebAssembly**: the .NET runtime and the app's assemblies run in the browser.

The obvious question about eQuantic.UI is what its model buys against Blazor. That question deserves numbers anyone can rerun, not a pitch. They live here, beside the code they measure, so each release can measure them again.

> **Status: the first run is published** ([`results/20261212-193053-62f1faf7`](results/20261212-193053-62f1faf7/), on `main` at 62f1faf7f, 16 rounds on a GitHub-hosted runner). The fairness rules below were committed before any measurement ran, on purpose. Results land in `results/` with raw JSON, and `REPORT.md` and `REPORT.json` are written from the latest one by the harness's report writer, never by hand, with every figure where Blazor wins. In that run every page of the WebAssembly app still linked a stylesheet it does not have, and was answered 404. The link is gone, so the next run measures the app without it.

## The app

One app, **BenchBoard**, implemented three times with the same screens, data and element `id`s (what each one exposes is in [`apps/CONTRACT.md`](apps/CONTRACT.md)):

- `/` is a filterable, sortable list of 100 deterministic items, where an item can be added and its status toggled.
- `/grid` is 1,000 rows by 6 columns, with sorting, row selection, and an inline numeric edit that recalculates the total.
- `/form` has 8 validated fields, a submit to the server and a confirmation.

No implementation uses a third-party component library. All three use the system font and the same visual target, and every report carries screenshots of the three.

## What gets measured

- **Bytes on the wire until interactive**, cold and warm cache, per route. This is always the total page, never one framework's runtime against another's whole page. Every response records the `Content-Encoding` its server sent, and the bytes counted are the ones that crossed the wire.
- **Time to the first working click**, meaning the first click that produces the expected change in the DOM, verified by the harness. It is measured under a throttled network, plus FCP and LCP. The main network profile is a weak 4G: 1.6 Mbps down, 750 Kbps up, 150 ms RTT, with a 4× CPU slowdown.
- **Click latency after load**, over 30 repetitions, median and p95, for:
  - a toggle;
  - typing in the filter;
  - sorting 1,000 rows;
  - an inline edit;
  - a route change;
  - a form submit.
- **Memory:**
  - the browser's JS heap after each route and after repeated navigation, stated with its caveats for WebAssembly;
  - the server's memory per connected session (1, 10 and 50), for all three, not only for Blazor Server.
- **Context:**
  - the clean build time;
  - the published artifact's size, as a package consumer's publish would be: the eQuantic.UI app builds against this repository's projects, which a publish would otherwise copy with their XML documentation files and their symbols, and a publish from the packages carries neither, so the app's publish leaves them out (`PublishReferencesDocumentationFiles=false`, and the SDK projects' `.pdb` removed from the publish list);
  - the app's lines of code, counted by `cloc` over the same BenchBoard files in all three: the three pages, the layout, the startup (`Program.cs`, and the browser's too for WebAssembly) and the stylesheet where the visual target is written apart from the pages, never the template's scaffolding the contract asks for none of (Blazor's reconnect modal, error and not-found pages, root component and router);
  - what each does offline.

## Fairness rules

1. Same app, same data, same selectors, same gestures. A difference in behaviour is a benchmark bug, and it is fixed before anything is measured. The harness checks that the three behave alike before each run. Each gesture is read once the page waits for no answer of its server, over HTTP or over a circuit, and has stopped changing. A call that is never answered fails the run by name, not as a difference, and so does a request of an app's page that is answered with an error, or a WebSocket that never opens. The run's `parity.json` keeps what each browser said meanwhile.
2. Official templates and production defaults. Blazor is the Blazor Web App template of the pinned .NET SDK, with prerendering on, as it ships; eQuantic.UI is `dotnet new equantic-app`. Any optimization is written down and applied to all three by the same criterion.
3. Non-default variants are separate, labelled runs, never mixed into the main one: standalone Blazor WebAssembly, WebAssembly with AOT, the Auto render mode, manual bundle tuning.
4. Always the total page: everything the browser downloads until the page is interactive.
5. Where Blazor wins, it goes in the main table. Blazor Server will send the fewest bytes up front, and Blazor WebAssembly will cost the server almost nothing per user. Both are stable and supported by Microsoft, and eQuantic.UI is a preview. That asymmetry is stated here, not buried.
6. No inherited marketing numbers. Only what the harness measured in a given run, with pinned versions and a date.
7. All three implementations are open. If the Blazor code looks unfair, open a PR. The run is repeated and the report updated, with credit.
8. Same machine, same emulated network, same browser, same session. The order of the frameworks is shuffled in every round.
9. One HTTP/2 reverse proxy in front of all three, over TLS, as a browser needs for HTTP/2. A page that loads many modules and a page that loads few are then compared on the protocol a production site uses, not on HTTP/1.1's limits.
10. The main run is on a GitHub-hosted runner, whose machine anyone can see and use. A run on a person's machine is exploratory, and is labelled as such.
11. The limitations are declared:
    - one app;
    - Chromium only;
    - an emulated network;
    - WebAssembly memory measured with its caveats stated;
    - no PWA or offline mode in the main run;
    - Chrome DevTools' network emulation does not shape a WebSocket, so Blazor Server's circuit is not slowed by the emulated network (its click latencies understate a real mobile network, and the report says so);
    - a warm load is not a cache hit: Chromium does not cache over a certificate it was told to ignore, so the proxy's local certificate makes warm equal cold until the certificate is trusted by the machine.

## Run it

```bash
./benchmarks/run.sh            # the main run: builds, serves, measures, writes results/<run>/, REPORT.md and REPORT.json
./benchmarks/run.sh --quick    # a smoke run of two rounds, under benchmarks/.smoke/, never published
```

It needs the .NET SDK `global.json` pins, `cloc` (for the lines of code) and the browser the harness installs itself. It
commits nothing: the run's raw JSON, its `ENVIRONMENT.md`, `REPORT.md`, `REPORT.json` and the README's benchmark section are files in
the working tree for a person to read before committing them. The harness's tests (`dotnet test
benchmarks/harness/BenchBoard.Harness.Tests`) drive the parity check over pages of their own, in the browser the harness
installs, and include the report writer's: a sample result must fill every placeholder
and leave none behind, and the committed `REPORT.md` and `REPORT.json` must be the writer's own output.

## The arithmetic of a game

[`arithmetic/`](arithmetic/README.md) measures something else, with a script of its own: what a vehicle's physics and an
engine's sound cost in C# compiled to JavaScript, beside .NET and the same code written by hand. It compares no
framework, and it is no part of the runs or of the report above.

## How a run is published

The [Benchmarks workflow](../.github/workflows/benchmarks.yml) runs by hand and on each release tag. When a full run ends with
its parity held, the workflow opens a pull request with the run's folder and the report, `REPORT.json` and README section the
harness wrote from it, and nothing else. A person reads the numbers and merges it: nothing reaches `main` without that. A quick
run never opens one, nor does a run that failed its parity check or stopped halfway. Every run's artifact holds what it
wrote, with the servers' logs, which are never committed.

- The pull request goes into the branch that was measured, and into `main` when a release tag was.
- A run that started before the latest published one joins the history, and the report stays the latest run's.
- GitHub holds the checks of a pull request a workflow opened until a person with write access selects **Approve workflows to
  run** on its page.

[`publish-run.sh`](publish-run.sh) is what the workflow calls, and `./benchmarks/publish-run.sh --self-test` proves it over a
repository of its own, as CI does.

## `REPORT.json`

The same figures as `REPORT.md`, for a program to read: the site's benchmark page, at
[ui.equantic.tech/benchmarks](https://ui.equantic.tech/benchmarks), is built from it. The report writer writes it beside
`REPORT.md` every time it writes that file: into a run's own folder, into `benchmarks/` when a run is published, and as
the pending file before any run is. A test fails when the committed file is not the writer's output.

- `schema` is the version of the shape, which moves when a member is renamed or removed; `state` is `pending` before the
  first published run and `measured` after it.
- `run` says which run it is: its `id`, `startedAt`, `commit`, `release` (null when the commit is not a release tag),
  `quick`, `rounds`, `detailRounds`, `seed`, `machine`, and `folder`, where its raw data is, relative to `benchmarks/`.
- `profile` is the main network and CPU profile, in words and in numbers; `frameworks` and `routes` are listed in the
  order every table uses.
- The tables of the report: `headline` (per framework, over the cold loads of `/`: `bytes`, `firstClick` and
  `firstPaint`, the FCP of the same loads), `parity`, `bytes` (per framework, route and cache, with each cold load's
  encodings and the protocols), `firstClick` (median, p95, FCP, LCP and a warm load's click, per route), `latency` (per
  profile and gesture, median and p95), `memory` (`heap` and `sessions`) and `context`.
- Every value says what it is, as a cell of `REPORT.md` does. A number is
  `{ "state", "value", "unit", "failed", "of" }`, with `value` raw in its `unit` (`bytes`, `milliseconds`, `seconds`,
  `count`: bytes are never KB). Its `state` is `pending` (`‹pending›`), `missing` (no round produced it, "no data"),
  `failed` (every load behind a headline figure failed, `failed (n of m)`, with `failed` and `of` and no value) or
  `measured`; a measured headline figure some of whose loads failed carries `failed` and `of` too. Words (an encoding
  mix, the protocols) are `{ "state", "text" }`, and a yes or no (parity passed, works offline) is
  `{ "state", "value" }`.

## How a run works

- **A pinned environment.** The .NET SDK is pinned by `global.json`, and Playwright with its versioned Chromium. eQuantic.UI is built from this repository at the run's commit, which the report names. When that commit is a release tag, the report names the release.
- **An `ENVIRONMENT.md` per run,** with the OS, CPU, RAM and every version.
- **One proxy for the three apps.** They are served behind the same local reverse proxy (`infra/`), with the proxy's own compression off, so each stack delivers what it would in production.
- **One harness drives the three apps** through the same steps: Playwright with the Chrome DevTools Protocol, written in C#.
- **The main matrix runs 15 cold rounds per cell** at least. The first round is discarded as warm-up, and the report says so. Every round keeps its raw JSON, with medians and p95, and a failed round is recorded as a failure.
- **One command** builds, serves, measures and writes the report. The target is that someone outside the project reproduces a run in under 30 minutes.

## Layout

```
benchmarks/
  apps/
    equantic-ui/          BenchBoard in eQuantic.UI, built from this repository
    blazor-server/        BenchBoard in a Blazor Web App, Interactive Server
    blazor-webassembly/   BenchBoard in a Blazor Web App, Interactive WebAssembly
    shared-data/          the deterministic data generator and its seed
  harness/                the measurement, its scenarios and network profiles, and the report writer
  infra/                  the HTTP/2 reverse proxy shared by the three apps
  arithmetic/             a game's arithmetic in .NET, transpiled and by hand, with a script of its own
  results/                one folder per published run: raw JSON and its report
  REPORT.md               the latest run, and the history
  REPORT.json             the latest run's figures, for a program to read
  run.sh                  build, serve, measure, report
  publish-run.sh          the pull request that publishes a run, for the workflow
  benchmarks.sln          the benchmark's own solution
```

This folder has its own solution and its own workflow. It is not part of the repository's main build, so a pull request's CI does not pay for the measurement, which runs by hand and on each release tag. The harness's tests are an exception: CI's `benchmark-harness` job runs them whenever a change touches `benchmarks/`, the root `README.md`, `global.json`, the benchmark's workflow or the CI workflow, so a hand edit to `REPORT.md`, `REPORT.json` or the README's section fails the pull request. So is the eQuantic.UI app's build: CI compiles it on every change of the code, so a change of the framework that the app does not compile with is met before a release tag.

MIT licensed, as eQuantic.UI is.
