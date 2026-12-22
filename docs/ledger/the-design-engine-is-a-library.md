- **2026-12-21 · The design engine is a library an editor or a server composes**: `eQuantic.UI.Design`, which the VS
  Code visual editor stands on, was an executable reached only through newline-delimited JSON on stdin. It is now a
  library of surface class `tool`, published as its own package. A host composes it with `AddDesignEngine()`, and
  `DesignEngine.Handle` is the one door. Each method of the protocol is an `IDesignOperation` found by its name. A
  host registers its own operations beside the engine's, and two operations for one method stop the engine from being
  built, naming both. A host can also add `IPaletteSource`s and `IPropertyOptions`. `eqdesign` is now
  `eQuantic.UI.Design.Host`, a stdio host of the library, and the extension starts it as before. The engine runs
  inside an ASP.NET Core server, measured through a real pipeline. A host names the directories a request may reach
  (`DesignEngineOptions.Roots`), or allows any path, which only the stdio host does, and an engine given neither is
  not built: CodeQL showed paths from a request reaching the file system once the engine sat behind an endpoint. A
  page's `Build()` still runs in a child process per frame, which isolates crashes and is not a sandbox. That process
  is handed none of the server's variables. `eqphoton` travels inside the package and is copied beside a consuming app's output. Two guards
  keep the engine out of an app: no file of either SDK names it, and eqc's build loop writes no `$eq.origin` into an
  app's modules or a referenced project's. A page of an app whose `Program.cs` is top-level statements, as
  the web template writes it, is drawn natively, where the engine refused the project (#2621). Closes
  [#2587](https://github.com/eQuantic/equantic-ui/issues/2587).
  Proposed and archived through OpenSpec (`openspec/specs/design-engine`).
