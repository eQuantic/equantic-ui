- **2026-12-12 · The benchmark's first run is published**, as part of #2194:
  `benchmarks/results/20261212-193053-62f1faf7`, measured on `main` at 62f1faf7f (after #2290, #2295 and #2301) by the
  Benchmarks workflow, 16 rounds on a GitHub-hosted runner, and written into `REPORT.md`, `REPORT.json` and the root
  README by the harness's report writer. On `/`, cold, under a weak 4G with a 4x slower CPU: eQuantic.UI 326.7 KB to its
  first working click at 2,243 ms, Blazor Server 148.8 KB at 1,736 ms, Blazor WebAssembly 2,209.7 KB at 14,415 ms.
  eQuantic.UI paints first (300 ms against 392 and 396), matches both on the light gestures unthrottled (16 ms), answers
  the heavy gestures sooner than Blazor Server on the weak 4G (an inline edit in 513 ms against 2,044), and holds 846 KB
  per session on the server at 50 sessions against Blazor Server's 1,642 KB and Blazor WebAssembly's 773 KB. Blazor
  Server wins the first load's bytes and the first click, Blazor WebAssembly wins the heavy gestures on the weak 4G, and
  both Blazors win them unthrottled. The run's raw JSON and screenshots are committed; its server logs are left in the
  workflow's artifact.
