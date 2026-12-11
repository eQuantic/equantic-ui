Every build and suite below runs through the host's lock, kept exactly so:
`python3 scripts/one-build-at-a-time.py -- <command>`, with `MSBUILDDISABLENODEREUSE=1` and
`-p:UseSharedCompilation=false`. `TestRuntime` means `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`.
"Measure" means: build `samples/DefaultUIDashboard` in Release, run it with `dotnet run --no-build` and
`ASPNETCORE_ENVIRONMENT=Production` on a free port, run
`python3 scripts/measure-page-downloads.py http://127.0.0.1:<port> --modules --json <file>`, stop it, and
write the numbers beside the before table of the first change's design.md
(`sdk-components-1-a-stateless-static-class-crosses-as-functions/design.md`, under
`openspec/changes/archive/` once that change has shipped). This change is one pull request, and the order of the four is in the first change's design.md,
Decision 8. Every group leaves every suite green. A pin moves only where a task names its `EQ_UPDATE_*`.

## 1. Slice 1: a static class that holds no state crosses as functions (5 points)

- [x] 1.1 Record the baseline with "Measure" on `main`, and list every static class in the SDK and
      the samples the rule reaches (no static field, no static auto-property, no static constructor),
      with the pins each moves. Check: the list is written into design.md, Decision 6.
- [x] 1.2 eqc emits such a class's twin as one module per method, exporting `<Class>$<method>`, and a
      call to the method imports that function. Check: a compiler test with a stateless class (split)
      and one with a static field (kept whole), each failing without the change, and a Conformance
      case whose call result matches .NET's.
- [x] 1.3 Until the module set exists (the second change), each function stays exported from the
      runtime by the barrel, as the `UI` class is today. Check: `export-parity.spec.ts` finds every
      `UI$…` function, and an app's page that calls a factory builds and hydrates.
- [x] 1.4 The generated `AppUI` crosses the same way. Check: the sample's bundle shows no chunk that
      imports every app component, and each page's module imports only the factories it calls.
- [x] 1.5 Regenerate the component pins and the embedded twins with their variables, and read the diff.
      The only changes are `UI.x(` becoming `UI$x(` and the import lines. Check: the full Conformance
      suite, both sides, and `TestRuntime`.
- [x] 1.6 Docs: `CLAUDE.md`'s "Authoring: the declarative surface" says how a factory crosses. The
      wiki page that documents the factory surface, in every language, and a ledger file citing #2196.
- [x] 1.7 Prove it: "Measure". The runtime's bytes do not move yet, since every function still rides
      in `runtime.js`. The app's own chunks no longer carry every app component (the `AzulejoScreen-…`
      chunk every page loads today), so the per-page app bytes are compared against the baseline and written into design.md.
      Then the full Conformance suite and every sample's pages served, first load and navigation.

### Measured after (this tree, Release, `ASPNETCORE_ENVIRONMENT=Production`, the same script and the same routes)

| route | first load raw | gzip | br | modules | navigation raw | gzip | br | modules |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| `/` before | 1,362,548 | 551,102 | 454,790 | 4 | 0 | 0 | 0 | 0 |
| `/` after | 1,364,540 | 551,632 | 454,952 | 3 | 0 | 0 | 0 | 0 |
| `/code` before | 1,356,450 | 549,662 | 453,370 | 4 | 22,324 | 8,787 | 8,025 | 1 |
| `/code` after | 1,358,329 | 550,131 | 453,454 | 3 | 22,324 | 8,787 | 8,025 | 1 |
| `/azulejo` before | 1,357,038 | 548,063 | 451,772 | 6 | 22,912 | 7,188 | 6,427 | 3 |
| `/azulejo` after | 1,357,650 | 547,539 | 451,011 | 3 | 21,645 | 6,195 | 5,582 | 1 |
| `/404` before | 1,335,000 | 541,467 | 445,850 | 4 | 874 | 592 | 505 | 1 |
| `/404` after | 1,336,879 | 541,936 | 445,934 | 3 | 874 | 592 | 505 | 1 |

`runtime.js` went from 1,324,662 to 1,326,529 bytes raw (770 gzip, recorded in
`tests/eQuantic.UI.Server.Tests/Budgets/served-runtime/`): one function header and one barrel line for each of the
functions. Every route's first load lost the shared `AzulejoScreen-…` chunk, so its modules fell from four to three,
and no chunk or page imports `AppUI` whole: the dashboard's pages reach `AppUI$keptMask` and nothing else of it. The
bytes of a first load do not fall in this change (the library is still in `runtime.js`); the gain is the structure
the next three changes use.
