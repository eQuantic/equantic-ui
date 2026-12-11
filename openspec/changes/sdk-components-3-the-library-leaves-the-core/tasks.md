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

- [ ] 1.1 The barrel goes. `shared/components/index.ts` is no longer written, and `index.ts` and
      `runtime-exports.ts` lose `export * from './shared/components'`. `runtime-exports.ts`'s element
      engine and validation imports name their files. Every deferred owner module (`deferredTo`) leaves
      `index.ts`. Check: `tsc`, `TestRuntime`, and `export-parity.spec.ts` updated to read the
      manifest rather than the barrel.
- [ ] 1.2 The core guards (the first change's design.md, Decision 2): `EveryTwinInTheCoreIsImportedByTheCore` and
      `NoModuleIsInTwoOutputs`, reading the metafile. Check: each fails on a deliberately re-added
      `export *` and on a twin imported both ways, then passes.
- [ ] 1.3 The served-runtime budget measures the core's closure (`runtime.js` and its static chunks)
      at `SmallestSize`. Lower `Budgets/served-runtime.json` to the measured value. Check: the budget
      test fails at the old one-file measurement after the cut, and passes.
- [ ] 1.4 `docs/FLUTTER-PARITY.md`'s lowering row: the outcome holds now ("a page that builds no code
      surface never loads the code surface's lowering"), with this issue cited and the barrel sentence
      removed.
- [ ] 1.5 Docs: `CLAUDE.md`'s "Bundle Strategy" (runtime.js is the core; the components are modules
      a page imports where it reaches them), the wiki pages of slice 1 updated in every language, and
      a ledger file citing #2196.
- [ ] 1.6 Prove it: "Measure" on every route. Then the e2e suite on every sample's served pages,
      first load, navigation, and hydration with `__EQ_HYDRATION__.hydrated` true and no differences,
      the full Conformance suite, and `samples/SharedLibrary`'s pages.
