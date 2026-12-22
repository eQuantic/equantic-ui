# Proposal

Closes #2416, a Bug under #2069.

## Why

Proving #2403, the edit-to-view measure on a Mac showed dotnet watch reloading the projects after the first save, and hot reload degrading after the reload: pages mounted instead of hydrating, eqc loaded the project cold, a save took five seconds. Hot reload's start runs `dotnet msbuild -t:_EQuanticCompilerArguments` on the app, which builds its references, the Server among them, and every build of the Server ran `eqc runtime-set`, which emptied `wwwroot/runtime` and wrote the set again. Two builds with nothing changed wrote the same 622 files, every byte the same but the bundler's metafile, whose inputs come in the order bun read them. Yet every file was deleted and created again, and dotnet watch, which watches the Server's project in the source tree, read files deleted and added.

## What Changes

- **The set is built whole in the scratch folder** and written into the served folder file by file: a file of the same bytes is left as it was, a new or changed one is written, and one the set no longer holds is removed. A build that changed nothing changes no file there.
- **The metafile is written with every object's members in order of their names**, so the same set writes the same metafile.
- **A test**, `RuntimeSetIsWrittenInPlaceTests`, builds the set twice into one folder with this tree's eqc and bun: the second build leaves every file as it was, writes again one changed since, and removes one the set does not hold.

## Capabilities

### New Capabilities

(none)

### Modified Capabilities

(none: the served set is the same files and bytes. What moves is how they are written, so the change sets `skip_specs`.)

## Impact

- `src/eQuantic.UI.Compiler` (`RuntimeSetBuild`), a tool assembly, whose surface does not move.
- Tests: `RuntimeSetIsWrittenInPlaceTests` (Server).
- No public or developer surface moves. An app built from packages builds no Server.
