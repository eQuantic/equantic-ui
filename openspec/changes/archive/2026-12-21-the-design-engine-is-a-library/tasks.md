# Tasks

Closes #2587. One pull request, ending with the archive of this change.

## 1. The library and the host

- [x] 1.1 `src/eQuantic.UI.Design.Host` (assembly `eqdesign`, not packed) holds the stdio loop and references the library
      and `eQuantic.UI.Design.Photon`; `src/eQuantic.UI.Design` becomes a packable library with the surface class `tool`
- [x] 1.2 `IDesignOperation`, one class per built-in operation under `Operations/`, `DesignEngine` (dispatch, buffers,
      errors, the lock), `DesignEngineOptions`, `AddDesignEngine()`; a duplicate method throws at construction
- [x] 1.3 `IPaletteSource` and `IPropertyOptions`, consulted where design decision 5 says
- [x] 1.4 The Photon renderer found as design decision 6 says; `AppContext.BaseDirectory` read only when the assembly has no location
- [x] 1.5 The VS Code extension resolves the host from `src/eQuantic.UI.Design.Host` in a checkout, and `build-host.mjs`
      publishes that project
- [x] 1.6 Check against the real thing: the existing design tests pass through the library, their assertions unchanged, the stdio host
      answers over a real process, and the extension's host publish produces `eqdesign.dll`

## 2. The seams, proved

- [x] 2.1 An operation defined in the test project reached through the engine; two operations for one method refused,
      naming both; a palette source's entry and a property option's values reached through `palette` and `inspect`
- [x] 2.2 An ASP.NET Core server built with `AddDesignEngine()` answers `initialize` and `renderNative` for a fixture
      project with a PNG; two engines resolved from one container compile their own projects
- [x] 2.3 Each test fails without the change it proves (the duplicate check removed, the seam not consulted, a path or
      the renderer's place not checked)

## 3. The package

- [x] 3.1 `eQuantic.UI.Design.Photon`'s build output under `tools/eqphoton/`, its surface class `tool`, and
      `buildTransitive/eQuantic.UI.Design.targets` copying it beside a consuming app's output and publish
- [x] 3.2 `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` for the library; the surface class in
      `Directory.Build.targets` and its comment
- [x] 3.3 Check against the real thing: a local feed packed, a console app that references `eQuantic.UI.Design` restores,
      finds `eqphoton/eqphoton.dll` in its output, and renders a native frame through the engine

## 4. The guards

- [x] 4.1 A test reads every props and targets file of both SDKs and finds no reference to `eQuantic.UI.Design`
- [x] 4.2 A test runs eqc's build loop over an app and a referenced library and finds no `$eq.origin` in any module
- [x] 4.3 Each guard fails when its condition is broken (a reference added to `Sdk.props`, `DesignMode` turned on in the
      loop)

## 5. Documentation

- [x] 5.1 `CLAUDE.md`'s project structure and its surface classes name the library and the host
- [x] 5.2 The wiki's VisualEditor and PackageArchitecture pages, in every language they are written in: the engine as a
      library, the stdio host, and that the child process isolates crashes and is not a sandbox
- [x] 5.3 One ledger entry under `docs/ledger/`, citing #2587
- [x] 5.4 The company site searched for what the change alters, the finding written in the pull request
- [x] 5.5 After the second security review: the buffers checked with every other path, an unknown method changing nothing,
      a frame read only as one, and what the spec says of references and of a request's size held to what the code does
