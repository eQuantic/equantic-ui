# Proposal

Closes #2164, a Bug under #2069.

## Why

The runtime's twins of the SDK's own C# are committed under `src/eQuantic.UI.Runtime/src/shared/components`, and so were their source maps, 508 of them by 2026-12-14. A V3 map holds all of its mappings on one line, so any two pull requests that moved a line of the same C# changed that line of the same map and could never merge cleanly, whatever else they did. `UI.cs` holds every factory, so every two pull requests that touched a factory conflicted on `UI.ts.map`: on 2026-12-09, four of the five pull requests that went DIRTY within minutes of each other conflicted there alone, and each merge onto main made the others conflict again. 19 of the 112 commits on main since 2026-11-25 changed it. Since #2242 writes one module per factory, a factory added or moved in `UI.cs` moves the C# lines of every factory below it, so two pull requests that touch `UI.cs` conflict across about a hundred `UI$*.ts.map` files: #2348 against #2347 conflicted in every one of them, where the only real conflicts were two files.

The maps had one reader, the Server's build, whose `eqc compose-map` leads the served runtime's map through each twin's map down to the SDK's C# (#1108), and two tests, the twins' pins and the served map's.

## What Changes

- **The maps are a build output.** The runtime's project, which ships nothing, references the libraries the twins are transpiled from and writes the maps into its `obj` (`WriteTwinMaps`, through `eqc twin-maps`), only when a source or the tool changed. The Server's build asks for them before it builds the runtime's set, which `eqc runtime-set --twin-maps <maps>` composes with them (`compose-map --maps <modules> <maps>` does the same for one map). The Server references the runtime's project with no assembly and no package asset, so a clean checkout restores and orders it.
- **One place says how the twins are made.** `RuntimeTwins`, in the compiler, holds the twins' sources, their implicit usings, their compilation and the compiler's settings. The build and the twins' test both go through it, so the build writes the bytes the pinned modules were made with.
- **The committed maps leave the tree**, the `.gitattributes` line that marked them generated goes, and `.gitignore` names them. The twins' test stops writing and comparing them, and the served map's test reads the build's.
- **A guard:** `NoSourceMapIsCommitted` fails when git's index holds any `.ts.map` or `.js.map`.
- Nothing a developer using the SDK writes or meets changes: every file of the served runtime's set, its maps included, is the same bytes.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

(none: the served runtime's map leads into the SDK's C# as `dev-error-overlay` requires, byte for byte as before. What moves is where the twins' maps are made, so the change sets `skip_specs`.)

## Impact

- `src/eQuantic.UI.Compiler` (`RuntimeTwins`, `SourceMapComposer.ComposeFile`'s `mapsOf`, `RuntimeSetOptions`' `--twin-maps`), `src/eQuantic.Build` (`twin-maps`, `compose-map --maps`), `src/eQuantic.UI.Runtime` and `src/eQuantic.UI.Server` project files.
- Tests: `SharedComponentTranspilationTests` and `RuntimeSourceMapTests`.
- The compiler is a tool assembly: its surface is declared and never promised, and `ComposeFile`'s old signature goes.
