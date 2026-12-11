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

## 1. Slice 3: the rest of the library leaves the core (5 points)

- [x] 1.1 The barrel goes. `shared/components/index.ts` is no longer written, and `index.ts` and
      `runtime-exports.ts` lose `export * from './shared/components'`. `runtime-exports.ts`'s element
      engine and validation imports name their files. Every deferred owner module (`deferredTo`) leaves
      `index.ts`. Check: `tsc`, `TestRuntime`, and `export-parity.spec.ts` updated to read the
      manifest rather than the barrel.
      **Proved:** `shared/components/index.ts` is gone and `runtime-exports.ts` imports the element engine and the
      validation refusal from their files; the parity of the library is read from `modules.generated.json` by
      `runtime-set.spec.ts` and `primitives-exports.spec.ts` (`export-parity.spec.ts` names no barrel and holds the two
      doors as before). `TestRuntime`: `tsc`, then vitest 271 files, 4,164 tests passed.
- [x] 1.2 The core guards (the first change's design.md, Decision 2): `EveryTwinInTheCoreIsImportedByTheCore` and
      `NoModuleIsInTwoOutputs`, reading the metafile. Check: each fails on a deliberately re-added
      `export *` and on a twin imported both ways, then passes.
      **Proved:** `ServedRuntimeCoreTests` reads the metafile `BundleRuntime` keeps (`runtime.meta.json`):
      `EveryTwinInTheCoreIsImportedByTheCore`, `TheCoreExportsNoTwinOfTheLibrary_ButTheOnesABaseClassReads` and
      `NoModuleIsInTwoOutputs` pass on the served set, and `TheGuards_FailOnABarrelAndOnATwinInTwoOutputs_...` holds
      each guard to a metafile written with a barrel re-exported by the aggregator (it names `Button` and `index`) and
      with a twin in two outputs (it names `Card.ts`), and to one without either, which passes. No entry of the set
      names a module by an absolute path (slice 2's fa83c018a merged; the entries this change adds go through the same
      writer).
- [x] 1.3 The served-runtime budget measures the core's closure (`runtime.js` and its static chunks)
      at `SmallestSize`. Lower `Budgets/served-runtime.json` to the measured value. Check: the budget
      test fails at the old one-file measurement after the cut, and passes.
      **Proved:** the core's closure is 180,288 bytes gzipped at `SmallestSize`. Before the delta the budget test
      failed ("It shrank more than 5%"); with `Budgets/served-runtime/feat-the-library-leaves-the-core.json`,
      -186,231, the Server suite passes, `AChangeThatGrowsTheRuntime_RecordsItsOwnDelta` included. The delta is what
      the branch shrank the runtime by from where it leaves `main` (-193,659), less slice 2's own -7,428: recorded
      with `EQ_UPDATE_RUNTIME_BUDGET=1` from slice 2's head, the guard wrote -191,152, because this checkout's eqc
      builds slice 2's sources without their barrel, a set slice 2 never served, and the budget then failed its 1%
      ceiling. `RuntimeSourceMapTests` read a `SheetController` statement in the core and now finds it once in the
      set, outside the core.
- [x] 1.4 `docs/FLUTTER-PARITY.md`'s lowering row: the outcome holds now ("a page that builds no code
      surface never loads the code surface's lowering"), with this issue cited and the barrel sentence
      removed.
      **Proved:** the row says the outcome holds now, cites #2196 and names no barrel.
- [x] 1.5 Docs: `CLAUDE.md`'s "Bundle Strategy" (runtime.js is the core; the components are modules
      a page imports where it reaches them), the wiki pages of slice 1 updated in every language, and
      a ledger file citing #2196.
      **Proved:** `CLAUDE.md`'s Bundle Strategy says `runtime.js` is the core and the twins are modules of the set; the
      runtime's entry, aggregator and budget test say so in their comments. The wiki branch
      `feat/the-library-leaves-the-core`: Architecture, BuildFlow, Compiler and PackageArchitecture (515a038), and
      WriteOnceComponents and PackageArchitecture's sentence that still put the library inside `runtime.js` (706d9ec),
      in all five languages. The Web suite with `EQ_WIKI_DIR` on that branch passes. Ledger:
      `docs/ledger/2026-12-11-sdk-components-3-the-library-leaves-the-core.md`.
- [x] 1.6 Prove it: "Measure" on every route. Then the e2e suite on every sample's served pages,
      first load, navigation, and hydration with `__EQ_HYDRATION__.hydrated` true and no differences,
      the full Conformance suite, and `samples/SharedLibrary`'s pages.
      **Proved:** "Measure" on all 32 routes of three trees, written in the first change's design.md under "Measured
      after the third change": every first load is lighter than before the first change and than after the second
      (`/` 551,102 → 547,017 → 323,724 gzip; `/sheet` 542,112 → 561,567 → 434,255), and the routes whose navigation
      costs more are explained there from the metafile. `every-route.spec.ts` (chromium) passes against the dashboard in
      Production and in Development: all routes first and by a link, hydrated with the known differences only, no console
      error, no failed request; it now leaves out the hot reload's stream a framed page drops in Development, as it
      did the server's events. `hot-reload-code.spec.ts` passes (its hook gets the time a stale `dotnet run` takes).
      The consumer's path: 13 packages packed at 1.0.0-dev, a private `NUGET_PACKAGES`, `dotnet new equantic-app`, a
      `/notes` page with `Markdown(...)`, built in Release, served in Production and loaded in Chromium: the set comes
      from the package (9df08952d8537483), `/notes` fetches `Markdown.js` from it and hydrates with no error, and `/`
      fetches no `Markdown.js`. `samples/SharedLibrary`'s Web app, Release and Production, its one route loaded in
      Chromium: hydrated, no difference, no error. Suites, `--no-build`, each alone: Compiler 3,231 passed;
      Conformance with `EQ_REQUIRE_JS=1` 8,910 passed, 1 skipped; Web with `EQ_WIKI_DIR` on the wiki branch 2,389
      passed, 1 skipped; Server 761 passed; `TestRuntime` 4,164 passed.
