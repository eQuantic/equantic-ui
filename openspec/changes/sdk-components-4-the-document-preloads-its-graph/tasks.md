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

- [ ] 1.1 eqc's bundle worker returns each output's static imports, and eqc writes
      `wwwroot/_equantic/modules.graph.json` through a writer of `eQuantic.UI.Codegen`. For each page
      and layout module it holds the closure of the app's modules and of the runtime's set (through
      the manifest). Check: a compiler test over a page that imports a component which imports a
      chunk.
- [ ] 1.2 The shell writes one `<link rel="modulepreload" nonce>` per module of the core's closure
      and of the page's and the layout's closure, before the boot script. Check: a Server test reads
      the links of `/code`, and the page's CSP (`content-security`) admits each one in a browser with
      no console violation.
- [ ] 1.3 Prove it: "Measure" (the bytes do not move), and in a browser the resource timing of a
      first load of `/code` shows every module of its graph requested before the page's module has
      evaluated.
- [ ] 1.4 Docs: the wiki's page on what a page downloads, in every language, and a ledger file citing
      #2196.

## 2. Integration

- [ ] 2.1 "Measure" on the final tree and write the after table into the first change's design.md, beside the before one,
      for every route: first load and navigation, raw, gzip and Brotli, and the module count.
- [ ] 2.2 Check the issue's "Done when": no page loses a component on first load, navigation,
      hydration or hot reload (the e2e runs of the second change's 1.9, the third's 1.6 and this change's
      1.3), and the budget holds the core (the third change's 1.3). Then `./scripts/check-openspec.sh`
      and the archive of this change.
