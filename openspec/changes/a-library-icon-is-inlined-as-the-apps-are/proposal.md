# Proposal

Closes #2594, a Bug under #2498, found while proving #2246 in `samples/SharedLibrary`.

## Why

A component of a class library that draws a glyph of an icon pack, `Icon(LucideIcons.Hand)`, built with no diagnostic,
and the page that placed it failed in the browser with `ReferenceError: LucideIcons is not defined`. The app's own page
that names the same glyph has always worked.

eqc writes a pack's glyph as its data, read from the initializer the pack's source holds. The SDK lists the sources of
every pack the app reaches and eqc added them to the app's compilation, and to it alone. Each referenced project is a
compilation of its own (#624), which read the pack from its assembly, where a property has no initializer to read, so
the module kept the name `LucideIcons.hand`, a class no module declares.

## What Changes

- **A referenced project's compilation holds the packs' sources**, as the app's does, so a glyph a library names is
  written as its data. It holds whether the app names a glyph of the pack too, or only the library does.
- **The packs are parsed once** for a build, and every compilation of it shares the trees.
- **A save stays warm.** A warm build recognises a pack's file in a library's compilation as none of the library's own,
  and a pack that was edited is read again by the libraries as by the app.

A developer writes nothing new. eqc alone changes, and no public or developer surface moves.

## Capabilities

### Modified Capabilities

- `referenced-projects`: a glyph of an icon pack a library names is inlined as the app's own.
