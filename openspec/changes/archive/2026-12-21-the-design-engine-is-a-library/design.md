## Prior art

**Flutter.** The Flutter Property Editor in VS Code and IntelliJ is driven by the Dart analysis
server, through two custom requests, `editableArguments` and `editArgument`
([their LSP types](https://dart.googlesource.com/sdk/+/stable/pkg/analysis_server/tool/lsp_spec/custom/editable_arguments.dart)).
The source is the model: the editor asks the server which arguments of a constructor call can be
edited, and the server answers with an edit to the Dart file. The analysis server takes extensions
through `analysis_server_plugin`, for Dart 3.10 and later
([its README](https://dart.googlesource.com/sdk/+show/stable/pkg/analysis_server_plugin/README.md)):
a plugin adds rules, fixes and assists to the server rather than forking it. Two lessons hold here.
The engine is a server behind a protocol, which any editor can drive. And it is extended by plugging
into it, never by copying it. What Flutter pays is that the engine lives only as a process: a tool
that wants it in its own process cannot have it.

**Blazor** has no visual designer. Its tooling stops at `dotnet watch` and hot reload, so there is
no engine to extend.

**.NET MAUI.** XAML Hot Reload and the Live Visual Tree live inside Visual Studio. They are closed,
and no other editor can reuse them.

**.NET itself.** Roslyn finds analyzers and code fixes through MEF exports. ASP.NET Core composes a
server through `Microsoft.Extensions.DependencyInjection` and the options pattern.

**What this design does.** It keeps Flutter's two lessons: the source is the model, and the engine is
extended by plugging in. It adds what Flutter's engine lacks, by making the engine a library first:
behind stdio for an editor, or in a server's own process. Its seams use the composition a .NET server
already has, dependency injection, rather than a plugin loader of its own.

## Decisions

**1. Two projects, one package.** `eQuantic.UI.Design` is the library and the package.
`eQuantic.UI.Design.Host` keeps the assembly name `eqdesign`, so the VS Code extension starts the
same file. The host references `eqphoton` as a project, as the engine did, so `eqphoton.dll` still
lands beside `eqdesign.dll` in every build and publish.

**2. Operations are strategies, and the session keeps its logic for now.**
- `IDesignOperation` has a `Method` and an `Invoke(DesignSession, DesignParams)`. Each built-in
  operation is a class of its own file under `Operations/` that calls the session's method of the
  same name.
- Moving each method's body out of `DesignSession` is a later step, the strangler the transpiler's IR
  took. This change makes the seam, and the dispatch no longer knows any operation by name.
- `shutdown` stays the host's: it ends the stdio loop, which an engine inside a server does not have.

**3. `DesignEngine` is the one door.**
- `Handle(DesignRequest)` answers with a `DesignResponse`. It applies the request's buffers, finds the
  operation by its method, and turns an exception into the response's error, as the host's loop did.
- It holds a lock around its session, so concurrent calls never interleave inside it.
- A server holds one engine per project. The engine and its session are transient in DI, so each
  resolve is a fresh pair, and the operations and seams are singletons.

**4. A duplicate fails at construction.** Two operations with one method name throw when the engine is
built, naming the method and both types. A host that meant to replace a built-in operation learns it
before the first request, never from an answer that came from the wrong one.

**5. The palette and the property options are open.**
- Palette: the built-in source is the app's surfaces and the framework's `UI`, as today. Every
  registered `IPaletteSource` follows, with the source label it gives. The palette keeps its own rules
  (distinct by name, the app's entries first) over the whole set.
- Property options: an enum's members come first, as today, then every `IPropertyOptions` in
  registration order, then the siblings of a static scale (`Space.S3`).

**6. Where `eqphoton` is found.**
- In order: `DesignEngineOptions.PhotonRenderer`, then `eqphoton/eqphoton.dll` beside the library's
  assembly (a consuming app's output, filled by the package's `buildTransitive` targets), then
  `eqphoton.dll` beside it (the host's output and the tests').
- `AppContext.BaseDirectory` only when the library's assembly has no location, bundled into a single-file app. Otherwise,
  in a server, it is the server's directory, not the engine's. The package's targets keep `eqphoton/` out of the bundle.

**7. What `eqphoton` carries.** Its build output is packed whole, minus `.pdb`, under
`tools/eqphoton/`, as the SDK packs `eqc` under `tools/net10.0/`. A program a package runs travels
complete. Its own surface class is `tool`, which `scripts/check-package-surface.cs` reads.

**8. A host names the directories a request may reach.** Added when CodeQL showed paths from a request reaching the file
system once the engine sat behind an endpoint.
- `DesignEngineOptions.Roots` names them, and `AllowAnyPath` is for a host whose caller is the machine's own user, as the
  stdio host's is. A session given neither is not built: the choice is made, never defaulted.
- The session checks each path at the top of the method that takes it, and not `DesignEngine` at its door, so a host that
  calls the session directly is held to it too.

**9. A host's operation has arguments of its own.** `DesignParams.Arguments` holds every field the protocol does not
declare. An answer with edits in several files is a later change (#2603).

**10. Wiring is options with a scope, and an operation.** The issue asked for a fourth seam, providers of the members that
fit a parameter. `IPropertyOptions` is given a `PropertyContext`, the construction among it, so a source offers what is in
scope there. An operation that needs more reads `DesignSession.Open`. A fourth interface would repeat both.

## Risks

- **The engine runs user code.** The child process is the boundary for a crash, not for an attack. A
  server that hosts projects it does not trust runs the engine in an isolated environment per project.
  The design page and the wiki say so in those words.
- **The package is heavy.** `tools/eqphoton/` carries the native track's assemblies. Only an editor or
  a server installs it, and the first guard keeps it out of every app.
