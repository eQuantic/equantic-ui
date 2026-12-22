## Why

Closes #2587, a feature of #198 ("The tracks in flight").

The design engine is what the VS Code visual editor stands on. It compiles the open buffer against
the real project, maps every rendered node back to the C# that built it, and writes structural edits
as C#. Today it is reachable only one way: `src/eQuantic.UI.Design` is an executable, `eqdesign`,
that is not packed, and its 18 operations are dispatched by one `switch` over newline-delimited JSON
on stdin. An editor that is not VS Code, or a server that wants the engine in its own process, has
no way in but to start that executable or copy the engine. A copy drifts from the compiler it
depends on, whose surface is `tool` and changes at any version.

## What Changes

- **`eQuantic.UI.Design` becomes a library**, published like `eQuantic.UI.Compiler`, with the surface
  class `tool`: no compatibility promise. It holds the session, the protocol's records, the built-in
  operations and their registration through `Microsoft.Extensions.DependencyInjection`.
- **`eQuantic.UI.Design.Host` is the stdio host**, assembly `eqdesign`, not packed. It wires the
  library to stdin and stdout, and nothing else. The VS Code extension starts it as it starts
  `eqdesign` today. Only the path it resolves from a repository checkout moves.
- **Operations are strategies.** Each method of the protocol is an `IDesignOperation`, reached by its
  method name through `DesignEngine`. A host registers its own operations beside the built-in ones,
  and two operations answering the same method stop the engine from starting, naming both types.
- **Two more seams.** An `IPaletteSource` adds components to the palette, after the app's own and the
  framework's. An `IPropertyOptions` offers the values a property may take for a type the engine
  does not know.
- **The engine runs inside a server's process.** `DesignEngine` serializes the calls to its session,
  so a server can hold one engine per project and call it from concurrent requests. The page's
  `Build()` still runs in a child process per frame. That child isolates crashes, and it is not a
  sandbox: a host that runs code it does not trust isolates it itself, and the documentation says so.
- **`eqphoton` travels in the package.** The Photon renderer the session starts for each native frame
  is packed under `tools/eqphoton/`, and the package's `buildTransitive` targets copy it beside the
  consuming app's output. `DesignEngineOptions.PhotonRenderer` overrides where it is looked for.
- **A host names the directories a request may reach**, in `DesignEngineOptions.Roots`, or allows any path, which only a
  host whose caller is the machine's own user does. A request that names a path outside them is refused before anything is
  read, and a session given neither choice is not built.
- **A host's operation reads arguments of its own**, in `DesignParams.Arguments`, and `IPropertyOptions` is given the
  construction a property belongs to, so what it offers can depend on what is in scope there.
- **Two guards.** A test fails if either SDK brings the engine's package or project into an app, so
  the engine is never an app's runtime dependency. A test runs eqc's own build loop over an app and a
  library it references, and finds no `$eq.origin` in any module: an origin names a source file's
  full path, and in a published app it would be a leak.

## Capabilities

### New Capabilities

- `design-engine`: the engine as a library, its operations and seams, the stdio host, the engine
  inside a server, and the guards that keep it out of an app.

### Modified Capabilities

None.

## Impact

- **Parts reached:** `src/eQuantic.UI.Design` (library), `src/eQuantic.UI.Design.Host` (new),
  `src/eQuantic.UI.Design.Photon` (packed into the library, surface class `tool`), the VS Code
  extension's host path (`extensions/vscode/src/extension.ts`, `scripts/build-host.mjs`),
  `Directory.Build.targets` (the surface class), the solution file, the tests.
- **Public surface:** a new package, `eQuantic.UI.Design`, of class `tool`, declared in its own
  `PublicAPI.Unshipped.txt`. No contract assembly moves. The developer surface does not move: an app
  never references the engine.
- **Developer:** nothing changes for an app. An editor or a server installs `eQuantic.UI.Design` and
  writes `services.AddDesignEngine()`.
- **Principles:** "prefer the mechanism .NET already has" (dependency injection, the options pattern,
  NuGet's `buildTransitive`), "an instrument that fails beats one that warns" (a duplicate method
  stops the engine, two guards fail a build that ships the engine or an origin), "one type per file".
