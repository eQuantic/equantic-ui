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

## 1. Slice 4: the document preloads the page's graph (3 points)

- [x] 1.1 eqc's bundle worker returns each output's static imports, and eqc writes
      `wwwroot/_equantic/modules.graph.json` through a writer of `eQuantic.UI.Codegen`. For each page
      and layout module it holds the closure of the app's modules and of the runtime's set (through
      the manifest). Check: a compiler test over a page that imports a component which imports a
      chunk.
      **Proved:** the worker reads each output's static imports with bun's own parser (`Bun.Transpiler.scanImports`, on
      the text the browser parses: bun's metafile leaves an external import such as `@equantic/runtime/CodeEditor.js` out of an
      output's record); `ModuleBundler.Graph` holds them, the manifest carries the set's own graph (`imports`, from the set's
      metafile), and `PageModuleGraph` writes `modules.graph.json` through `JsonWriter`. `ThePagesModuleGraphTests` (Conformance,
      through eqc's own build and the real bun, since the Compiler suite has no bun): a page imports an app component another page
      imports too (a chunk) and `CodeEditor`; the page's app half equals what its files reach read as the browser reads them, its
      runtime half equals the closure of `CodeEditor.js` read from the set's metafile, and the other page does not reach the editor.
- [x] 1.2 The shell writes one `<link rel="modulepreload" nonce>` per module of the core's closure
      and of the page's and the layout's closure, before the boot script. Check: a Server test reads
      the links of `/code`, and the page's CSP (`content-security`) admits each one in a browser with
      no console violation.
      **Proved:** `ModulePreloadTests` (Server): the probe page at `/code`, in Production and in Development, gets the core's
      closure (the dev runtime's in Development, never both), the page under `?v=<BuildId>`, the app chunk and the code editor's
      closure, each once, each with the nonce the response's policy names, between the import map and the boot; a page the graph
      does not hold, an app with no graph and a graph of another set preload the core (and the app's own files); a graph written
      again is read again. `ShellNonceTests` counts a module preload among the elements that carry the nonce. In Chromium,
      `content-security.spec.ts` (every route, first load and by link) and `document-preloads.spec.ts` report no violation, in
      Production and in Development.
- [x] 1.3 Prove it: "Measure" (the bytes do not move), and in a browser the resource timing of a
      first load of `/code` shows every module of its graph requested before the page's module has
      evaluated.
      **Proved:** "Measure" with `--check-preloads` (the script now compares each document's links with its first load,
      URL for URL): 32 of 32 routes preload exactly their first load's modules, in Production and in Development; every module
      count is unchanged and the set's hash is the third change's (9df08952d8537483). `document-preloads.spec.ts` (chromium):
      `/code`'s 50 modules are each fetched once, exactly the 50 its links name, every one requested before the page's module
      had arrived; its control, the same document with its links taken out, sees the page's imports requested after it.
- [x] 1.4 Docs: the wiki's page on what a page downloads, in every language, and a ledger file citing
      #2196.
      **Proved:** the wiki branch `feat/the-document-preloads-its-graph` (c6359e7, on the wiki's master after slice 3's): BuildFlow and PackageArchitecture (the
      runtime's set section) and Performance, in all five languages; `CLAUDE.md`'s Bundle Strategy names `modules.graph.json`;
      ledger `docs/ledger/2026-12-11-sdk-components-4-the-document-preloads-its-graph.md`.

## 2. Integration

- [x] 2.1 "Measure" on the final tree and write the after table into the first change's design.md, beside the before one,
      for every route: first load and navigation, raw, gzip and Brotli, and the module count.
      **Proved:** "Measured after the fourth change" in the first change's design.md: all 32 routes, first load and navigation,
      raw, gzip, Brotli, module count and link count, beside the third change's numbers. The bytes moved by 170 to 275 per
      route, all in the app's own modules (the merges since the third's measurement), and no count moved.
- [x] 2.2 Check the issue's "Done when": no page loses a component on first load, navigation,
      hydration or hot reload (the e2e runs of the second change's 1.9, the third's 1.6 and this change's
      1.3), and the budget holds the core (the third change's 1.3). Then `./scripts/check-openspec.sh`
      and the archive of this change.
      **Proved:** chromium, the dashboard built in Release: `every-route.spec.ts` (every route first and by a link, hydrated
      with the known differences only, no console error, no failed request), `content-security.spec.ts` and
      `document-preloads.spec.ts` pass in Production and in Development; `hot-reload-code.spec.ts` passes. The consumer's path:
      13 packages packed at 1.0.0-dev, a private `NUGET_PACKAGES`, `dotnet new equantic-app` with a `/code` page holding a
      `CodeEditor`, built in Release and served in Production: `/code` carries 32 links (the core's 7, `CodePage.js?v=…`, then
      `CodeEditor.js` and its chunks under the package's set 9df08952d8537483), fetches exactly those 32, each once, draws the
      editor and hydrates with no difference and no error, and `/` preloads its 23 without the editor. The budget holds the
      core: this change moves the served core by 0 bytes from `main` (the set is the same files), so it records no delta. Suites,
      `--no-build`, each alone: Compiler 3,231 passed; Conformance with `EQ_REQUIRE_JS=1` 8,911 passed, 1 skipped; Web with
      `EQ_WIKI_DIR` on the wiki branch 2,389 passed, 1 skipped; Server 767 passed (again after slice 3's squash: 767);
      `TestRuntime` 4,164 passed. `./scripts/check-openspec.sh`: 142 validated, 0 failed.
