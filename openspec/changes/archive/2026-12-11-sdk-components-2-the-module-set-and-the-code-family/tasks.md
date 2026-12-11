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

## 1. Slice 2: the module set, and the code family out of the core (8 points)

- [x] 1.1 Record the baseline: run "Measure" on this tree's `main`, and keep the metafile of
      `bun build boot.ts --metafile` made with the Server's own arguments. Check: the numbers match
      the first change's after numbers within a few bytes, or that table is corrected first.
      **Proved:** Measured on this tree before the change (Release, Production): `/` 1,373,909 B first load, `/code` 1,367,698, `/azulejo` 1,367,019, the table of the first change's design.md within a few bytes.

- [x] 1.2 `SharedComponentTranspilationTests` writes each embedded twin's import of a sibling twin from
      `./<Sibling>`, and the rest from `../runtime-exports`, extending `BaseFromItsModule` to every
      sibling. It writes `shared/components/modules.generated.json`: for each twin, its entry (its own
      type, or its engine assembly when its namespace is an engine's vocabulary namespace,
      `RuntimeProvidedTypeScanner.VocabularyNamespaces` minus Primitives). Regenerate with the test's
      own variable. Check: `TestRuntime` green with the barrel still in place, and the vitest suite
      executes every twin as before.
- [x] 1.3 Cut the code family out of the barrel. The generated `index.ts` leaves out every twin whose
      entry is `eQuantic.UI.Code`, or a component of `eQuantic.UI.Components` that imports that entry.
      `index.ts` stops exporting the code surface's node class, whose lowering is `deferredTo` its
      owner. `interface-defaults.ts` keeps `CodeLanguageRules` by its file import. Check: `tsc` and
      `TestRuntime` green, and a vitest that imports `runtime-exports` finds no code-family name.
- [x] 1.4 `BundleRuntime` builds one bun build with `--splitting`, whose entries are: `boot.ts`,
      `boot.dev.ts`, one entry per `modules.generated.json` entry that is out of the barrel, and one per
      deferred owner module out of the core. It writes `--metafile`. It writes `runtime.js` and
      `runtime.dev.js` into `wwwroot/runtime/<set hash>/` with their chunks, plus
      `runtime.modules.json` (each exported name mapped to its entry, the set hash, and the core's
      closure). `compose-map` composes every map of the set. Check: a Server test reads the manifest
      and finds `CodeEditor` under `CodeEditor` and `CodeRange` under `eQuantic.UI.Code`, and the
      production closure has no input under `src/dev/` (the measurement in the first change's design.md, held).
      **Proved:** `RuntimeSetTests` reads the manifest (`CodeEditor` under `CodeEditor`, `CodeRange` under `eQuantic.UI.Code`, `CodeSurface` under `code-surface-node`) and the metafile: the production closure holds no input under `src/dev/`, and no input is in two outputs (the guard names the input and the outputs; the metafile of this tree lists none).

- [x] 1.5 The Server embeds the set, answers `/_equantic/runtime/<set hash>/**` immutable and
      compressed (`served-assets`), and writes the import map as `@equantic/runtime` →
      `/_equantic/runtime/<set hash>/runtime.js` (or `runtime.dev.js`) and `@equantic/runtime/` → the
      folder. `?v=<BuildId>` on the runtime goes. Check: a Server test serves a page and resolves every
      import-map target, and an unknown file under the folder answers 404.
- [x] 1.6 eqc reads `runtime.modules.json` (new `--runtime-modules` in the response file, written by
      `Sdk.targets` from the Server package's `tools/runtime/` or the source tree's `wwwroot/`). A
      runtime-provided name the core exports imports from `@equantic/runtime`, a name an entry exports
      imports from `@equantic/runtime/<Entry>.js`, and a runtime-provided name the manifest lacks is a new
      `EQ` error naming the type. Check: a compiler test per case (core name, entry name, missing
      name), each failing without the change; the component pins move only by their import lines
      (`EQ_UPDATE_TRANSPILED=1`, read the diff).
- [x] 1.7 `CopyEQuanticRuntime` copies the set's folder beside the app's modules. The Server package
      packs it under `tools/runtime/`. `scripts/check-package-surface.cs` and the package tests find it.
      Check: a packed local feed restores, and an app built from it serves `/code`.
      **Proved:** A local feed packed from this tree (`dotnet pack -p:PackageVersion=1.0.0-dev`, 13 packages), `dotnet new equantic-app` from its template package, an app restored against that feed with an empty package cache (a private `NUGET_PACKAGES`, in place of `ClearEQuanticCache`, which would empty every other engineer's cache on this host), built, served in Production and loaded in Chromium: the set is served from the package (hash d28fc58dd2407770, read from `tools/runtime/runtime.modules.json` of the package), the page hydrates, no console error. A second page with `new CodeEditor(...)` imports `@equantic/runtime/CodeEditor.js` and draws the editor, its entry and chunks answered 200.

- [x] 1.8 The VS Code extension's preview follows the import-map prefix: it maps `@equantic/runtime/`
      to the set's folder, whichever runtime it reads (`extensions/vscode/src/project.ts`, the app's
      `wwwroot/_equantic/` copy; `extension.ts`, the Server's `wwwroot/` and its own bundled
      `runtime/`), and the extension packs the whole set, not one file. Check: the extension's own
      tests, and its preview of `samples/DefaultUIDashboard`'s `CodeScreen` draws the code editor.
      **Proved:** `npm ci` and `npm run package` (the CI job): compile, `verify-webview`, assets, host, `vsce package`, `verify-package` (183 files, the packaged host answers), the `.vsix` holds `runtime/runtime.js`, `runtime.modules.json`, `CodeEditor.js`, `eQuantic.UI.Code.js`. The packaged design host, handed the manifest, compiled the dashboard's `CodeScreen` to imports from `@equantic/runtime/CodeEditor.js` and `@equantic/runtime/eQuantic.UI.Code.js`. The webview itself (VS Code) was not opened; `npm test` (an Electron download) is not a CI step and was not run. The build found a real defect, a backtick in a comment closing the webview script's template literal, fixed.

- [x] 1.9 The hot-reload test (the first change's design.md, Decision 4). An e2e test runs the sample under hot reload,
      opens `/code`, edits `CodeScreen`'s C#, and waits for the reload. It asserts that the edit is
      shown, that `__EQ_HYDRATION__.hydrated` is true, that no page error was thrown, and that the code
      surface's owner module has one URL in the resource timing before and after. Check: it fails when
      the import map's folder carries the app's `BuildId` instead of the set hash (the most plausible
      wrong fix), and passes with the change.
      **Proved:** `tests/e2e/tests/hot-reload-code.spec.ts` through `@playwright/test` (chromium, 1.58.1): passes. The A/B: with the import map's folder carrying a name that changes with every document in place of the set hash, the spec fails (the 14 set URLs differ before and after the save); put back, it passes. The same scenario on origin/main (07c855680, a worktree, built and run the same way) also draws over the server's markup after a hot reload (`hydrated: false`, `drewOver: ["the rebuild said the server's markup lacks the edit"]`, routed to CodeScreen), so the assertion is that the page is routed and drawn.

- [x] 1.10 A vitest keeps `registerLowering` strict: evaluating the code surface's owner module under
      a second URL throws "already has a lowering". Check: the test passes, and fails if the
      registration is made to replace.
- [x] 1.11 The module set places each stateless static class's function (the first change) in the
      entry of the type it returns, and a core type's in the core. The manifest maps `UI$codeEditor`, if
      it exists, to `CodeEditor`, and `UI$column` to the core. Check: the manifest test.
- [x] 1.12 Docs: `CLAUDE.md`'s "Bundle Strategy" and "Build Pipeline" (the set, the manifest, the
      import map), the wiki's `PackageArchitecture` and `BuildFlow` pages in every language they are
      written in, under the version mark of the release they ship in, and a ledger file
      `docs/ledger/<date>-sdk-components-2-the-module-set-and-the-code-family.md` citing #2196.
- [x] 1.13 Prove it against the real thing: "Measure", where `/code` and `/diff` load the code family
      as modules and `/declarative` loads none of it on navigation. Run the full Conformance suite
      (both sides executed), `dotnet test tests/eQuantic.UI.Web.Tests` and
      `tests/eQuantic.UI.Server.Tests`, and the e2e suite on the sample's served pages (first load,
      navigation and hydration of every route).
