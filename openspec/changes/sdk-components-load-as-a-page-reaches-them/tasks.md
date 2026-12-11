Every build and suite below runs through the host's lock, kept exactly so:
`python3 scripts/one-build-at-a-time.py -- <command>`, with `MSBUILDDISABLENODEREUSE=1` and
`-p:UseSharedCompilation=false`. `TestRuntime` means `dotnet build src/eQuantic.UI.Runtime -t:TestRuntime`.
"Measure" means: build `samples/DefaultUIDashboard` in Release, run it with `dotnet run --no-build` and
`ASPNETCORE_ENVIRONMENT=Production` on a free port, run
`python3 scripts/measure-page-downloads.py http://127.0.0.1:<port> --modules --json <file>`, stop it, and
write the numbers beside design.md's before table. Each group is one pull request, in order (design.md,
Decision 8), and leaves every suite green. A pin moves only where a task names its `EQ_UPDATE_*`.

## 1. Slice 1: the module set, and the code family out of the core (8 points)

- [ ] 1.1 Record the baseline: run "Measure" on this tree's `main`, and keep the metafile of
      `bun build boot.ts --metafile` made with the Server's own arguments. Check: the numbers match
      design.md's before table within a few bytes, or the table is corrected first.
- [ ] 1.2 `SharedComponentTranspilationTests` writes each embedded twin's import of a sibling twin from
      `./<Sibling>`, and the rest from `../runtime-exports`, extending `BaseFromItsModule` to every
      sibling. It writes `shared/components/modules.generated.json`: for each twin, its entry (its own
      type, or its engine assembly when its namespace is an engine's vocabulary namespace,
      `RuntimeProvidedTypeScanner.VocabularyNamespaces` minus Primitives). Regenerate with the test's
      own variable. Check: `TestRuntime` green with the barrel still in place, and the vitest suite
      executes every twin as before.
- [ ] 1.3 Cut the code family out of the barrel. The generated `index.ts` leaves out every twin whose
      entry is `eQuantic.UI.Code`, or a component of `eQuantic.UI.Components` that imports that entry.
      `index.ts` stops exporting the code surface's node class, whose lowering is `deferredTo` its
      owner. `interface-defaults.ts` keeps `CodeLanguageRules` by its file import. Check: `tsc` and
      `TestRuntime` green, and a vitest that imports `runtime-exports` finds no code-family name.
- [ ] 1.4 `BundleRuntime` builds one bun build with `--splitting`, whose entries are: `boot.ts`,
      `boot.dev.ts`, one entry per `modules.generated.json` entry that is out of the barrel, and one per
      deferred owner module out of the core. It writes `--metafile`. It writes `runtime.js` and
      `runtime.dev.js` into `wwwroot/runtime/<set hash>/` with their chunks, plus
      `runtime.modules.json` (each exported name mapped to its entry, the set hash, and the core's
      closure). `compose-map` composes every map of the set. Check: a Server test reads the manifest
      and finds `CodeEditor` under `CodeEditor` and `CodeRange` under `eQuantic.UI.Code`, and the
      production closure has no input under `src/dev/` (the measurement in design.md, held).
- [ ] 1.5 The Server embeds the set, answers `/_equantic/runtime/<set hash>/**` immutable and
      compressed (`served-assets`), and writes the import map as `@equantic/runtime` →
      `/_equantic/runtime/<set hash>/runtime.js` (or `runtime.dev.js`) and `@equantic/runtime/` → the
      folder. `?v=<BuildId>` on the runtime goes. Check: a Server test serves a page and resolves every
      import-map target, and an unknown file under the folder answers 404.
- [ ] 1.6 eqc reads `runtime.modules.json` (new `--runtime-modules` in the response file, written by
      `Sdk.targets` from the Server package's `tools/runtime/` or the source tree's `wwwroot/`). A
      runtime-provided name the core exports imports from `@equantic/runtime`, a name an entry exports
      imports from `@equantic/runtime/<Entry>`, and a runtime-provided name the manifest lacks is a new
      `EQ` error naming the type. Check: a compiler test per case (core name, entry name, missing
      name), each failing without the change; the component pins move only by their import lines
      (`EQ_UPDATE_TRANSPILED=1`, read the diff).
- [ ] 1.7 `CopyEQuanticRuntime` copies the set's folder beside the app's modules. The Server package
      packs it under `tools/runtime/`. `scripts/check-package-surface.cs` and the package tests find it.
      Check: a packed local feed restores, and an app built from it serves `/code`.
- [ ] 1.8 The VS Code extension's preview resolves `@equantic/runtime/` to the set's folder
      (`extensions/vscode/src/project.ts`, `extension.ts`). Check: the extension's own tests, and the
      preview of `samples/DefaultUIDashboard`'s `CodeScreen` draws.
- [ ] 1.9 The hot-reload test (design.md, Decision 4). An e2e test runs the sample under hot reload,
      opens `/code`, edits `CodeScreen`'s C#, and waits for the reload. It asserts that the edit is
      shown, that `__EQ_HYDRATION__.hydrated` is true, that no page error was thrown, and that the code
      surface's owner module has one URL in the resource timing before and after. Check: it fails when
      the import map's folder carries the app's `BuildId` instead of the set hash (the most plausible
      wrong fix), and passes with the change.
- [ ] 1.10 A vitest keeps `registerLowering` strict: evaluating the code surface's owner module under
      a second URL throws "already has a lowering". Check: the test passes, and fails if the
      registration is made to replace.
- [ ] 1.11 Docs: `CLAUDE.md`'s "Bundle Strategy" and "Build Pipeline" (the set, the manifest, the
      import map), the wiki's `PackageArchitecture` and `BuildFlow` pages in every language they are
      written in, under the version mark of the release they ship in, and a ledger file
      `docs/ledger/<date>-sdk-components-load-as-a-page-reaches-them-slice-1.md` citing #2196.
- [ ] 1.12 Prove it against the real thing: "Measure", where `/code` and `/diff` load the code family
      as modules and `/declarative` loads none of it on navigation. Run the full Conformance suite
      (both sides executed), `dotnet test tests/eQuantic.UI.Web.Tests` and
      `tests/eQuantic.UI.Server.Tests`, and the e2e suite on the sample's served pages (first load,
      navigation and hydration of every route).

## 2. Slice 2: a static class that holds no state crosses as functions (5 points)

- [ ] 2.1 Measure the rule's reach before writing it. List every static class in the SDK and the
      samples with no static field (a `const` excepted), no stored static property and no static
      constructor, and the pins each would move. Settle design.md's open question on that number:
      written down in design.md.
- [ ] 2.2 eqc emits such a class's twin as one module per method, exporting `<Class>$<method>`, and a
      call to the method imports that function. Check: a compiler test with a stateless class (split)
      and one with a static field (kept whole), each failing without the change, and a Conformance
      case whose call result matches .NET's.
- [ ] 2.3 The module set places each `UI`, `ChartsUI` and `Spreadsheets` factory function in the entry
      of the type it returns, and a core type's in the core. The manifest maps `UI$button` to
      `Button`. Check: the manifest test, and the metafile shows `UI$column` in the core and
      `UI$codeEditor`, if one exists, in `CodeEditor`.
- [ ] 2.4 The generated `AppUI` crosses the same way. Check: the sample's bundle shows no chunk that
      imports every app component, and each page's module imports only the factories it calls.
- [ ] 2.5 Regenerate the component pins and the embedded twins with their variables, and read the diff.
      The only changes are `UI.x(` becoming `UI$x(` and the import lines. Check: the full Conformance
      suite, both sides, and `TestRuntime`.
- [ ] 2.6 Docs: `CLAUDE.md`'s "Authoring: the declarative surface" says how a factory crosses. The
      wiki page that documents the factory surface, in every language, and a ledger file citing #2196.
- [ ] 2.7 Prove it: "Measure", where the pages that only call factories now load only the
      components they call (`/declarative` and `/` against the slice-1 numbers). Then every sample's
      pages served, first load and navigation.

## 3. Slice 3: the rest of the library leaves the core (5 points)

- [ ] 3.1 The barrel goes. `shared/components/index.ts` is no longer written, and `index.ts` and
      `runtime-exports.ts` lose `export * from './shared/components'`. `runtime-exports.ts`'s element
      engine and validation imports name their files. Every deferred owner module (`deferredTo`) leaves
      `index.ts`. Check: `tsc`, `TestRuntime`, and `export-parity.spec.ts` updated to read the
      manifest rather than the barrel.
- [ ] 3.2 The core guards (design.md, Decision 2): `EveryTwinInTheCoreIsImportedByTheCore` and
      `NoModuleIsInTwoOutputs`, reading the metafile. Check: each fails on a deliberately re-added
      `export *` and on a twin imported both ways, then passes.
- [ ] 3.3 The served-runtime budget measures the core's closure (`runtime.js` and its static chunks)
      at `SmallestSize`. Lower `Budgets/served-runtime.json` to the measured value. Check: the budget
      test fails at the old one-file measurement after the cut, and passes.
- [ ] 3.4 `docs/FLUTTER-PARITY.md`'s lowering row: the outcome holds now ("a page that builds no code
      surface never loads the code surface's lowering"), with this issue cited and the barrel sentence
      removed.
- [ ] 3.5 Docs: `CLAUDE.md`'s "Bundle Strategy" (runtime.js is the core; the components are modules
      a page imports where it reaches them), the wiki pages of slice 1 updated in every language, and
      a ledger file citing #2196.
- [ ] 3.6 Prove it: "Measure" on every route. Then the e2e suite on every sample's served pages,
      first load, navigation, and hydration with `__EQ_HYDRATION__.hydrated` true and no differences,
      the full Conformance suite, and `samples/SharedLibrary`'s pages.

## 4. Slice 4: the document preloads the page's graph (3 points)

- [ ] 4.1 eqc's bundle worker returns each output's static imports, and eqc writes
      `wwwroot/_equantic/modules.graph.json` through a writer of `eQuantic.UI.Codegen`. For each page
      and layout module it holds the closure of the app's modules and of the runtime's set (through
      the manifest). Check: a compiler test over a page that imports a component which imports a
      chunk.
- [ ] 4.2 The shell writes one `<link rel="modulepreload" nonce>` per module of the core's closure
      and of the page's and the layout's closure, before the boot script. Check: a Server test reads
      the links of `/code`, and the page's CSP (`content-security`) admits each one in a browser with
      no console violation.
- [ ] 4.3 Prove it: "Measure" (the bytes do not move), and in a browser the resource timing of a
      first load of `/code` shows every module of its graph requested before the page's module has
      evaluated.
- [ ] 4.4 Docs: the wiki's page on what a page downloads, in every language, and a ledger file citing
      #2196.

## 5. Integration

- [ ] 5.1 "Measure" on the final tree and write the after table into design.md, beside the before one,
      for every route: first load and navigation, raw, gzip and Brotli, and the module count.
- [ ] 5.2 Check the issue's "Done when": no page loses a component on first load, navigation,
      hydration or hot reload (the e2e runs of 1.9, 3.6 and 4.3), and the budget holds the core
      (3.3). Then `./scripts/check-openspec.sh` and the archive of each slice's change.
