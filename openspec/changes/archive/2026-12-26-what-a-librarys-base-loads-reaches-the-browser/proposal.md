# Proposal

Closes #2958, a Bug under #2901.

## Why

A component whose base class is in a class library was drawn by the server with what that base loaded, and by the browser
with the base's defaults: the page showed a price, then `0`. The build said nothing. The hydration manifest is written by
the SDK's source generator inside the app's own compilation, where a referenced project is metadata, so it named nothing
of the base. The same was true of every component of a library the generator does not run in.

## What Changes

- **What a base class loads crosses wherever the base is declared**: in the app, in a project it references, in a package
  that ships its sources. The developer writes nothing.
- **eqc describes what the generator could not see.** It compiles every one of those from its source, and it writes what
  such a component carries beside the bundle, in `_equantic/hydration.json`. The server reads it with the assembly's
  manifest, and the twin adopts by the same names. A component the app's own manifest says whole is not in the file, and
  an app with no such component has no file.
- **One rule describes both.** What crosses, how a server value is projected and what is refused (`EQ2114`, `EQ2117`) were
  the generator's own. They are in `src/Shared` now, linked into eqc and into the generator, so a base in a library is held
  to what a base in the app is held to, at the library's own file.
- **A base with no source fails the build.** A class, a record or a component over a type of a package that ships none was
  written over a name nothing defines, and the page threw as its modules loaded. It is `EQ2004`, as every other use of
  such a type.
- **The server says what it cannot carry.** With the file missing, its log names the component, the base that holds
  something and the file.
- **A component test keeps what such a base loaded** when a tap changes the page, as the browser does.

Reaches eqc, the source generator, the server and `ComponentTester`. The runtime does not change. No public surface and no
developer surface moves, and an app upgrades by building again. The rules followed are the product principle (nothing to
write, nothing to know) and "one concept is written once" of `docs/PRINCIPLES.md`.
