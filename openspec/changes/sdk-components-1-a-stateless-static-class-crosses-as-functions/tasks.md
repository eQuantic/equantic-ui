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

- [ ] 1.1 Record the baseline with "Measure" on `main`, and list every static class in the SDK and
      the samples the rule reaches (no static field, no static auto-property, no static constructor),
      with the pins each moves. Check: the list is written into design.md, Decision 6.
- [ ] 1.2 eqc emits such a class's twin as one module per method, exporting `<Class>$<method>`, and a
      call to the method imports that function. Check: a compiler test with a stateless class (split)
      and one with a static field (kept whole), each failing without the change, and a Conformance
      case whose call result matches .NET's.
- [ ] 1.3 Until the module set exists (the second change), each function stays exported from the
      runtime by the barrel, as the `UI` class is today. Check: `export-parity.spec.ts` finds every
      `UI$…` function, and an app's page that calls a factory builds and hydrates.
- [ ] 1.4 The generated `AppUI` crosses the same way. Check: the sample's bundle shows no chunk that
      imports every app component, and each page's module imports only the factories it calls.
- [ ] 1.5 Regenerate the component pins and the embedded twins with their variables, and read the diff.
      The only changes are `UI.x(` becoming `UI$x(` and the import lines. Check: the full Conformance
      suite, both sides, and `TestRuntime`.
- [ ] 1.6 Docs: `CLAUDE.md`'s "Authoring: the declarative surface" says how a factory crosses. The
      wiki page that documents the factory surface, in every language, and a ledger file citing #2196.
- [ ] 1.7 Prove it: "Measure". The runtime's bytes do not move yet, since every function still rides
      in `runtime.js`. The app's own chunks no longer carry every app component (the `AzulejoScreen-…`
      chunk every page loads today), so the per-page app bytes are compared against the baseline and written into design.md.
      Then the full Conformance suite and every sample's pages served, first load and navigation.
