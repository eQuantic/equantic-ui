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

- **A glyph a library names is read from the app's compilation**, which holds the packs' sources, when the library's own
  has no declaration of it, so it is written as its data. It holds whether the app names a glyph of the pack too, or only
  the library does, and for a pack that is not the SDK's, whose glyph a library's module was refused (EQ2004). A constant
  the glyph's value names is written as its value, since the class that holds it has no module, and a glyph the pack
  computes, with a method or a property of its own, stays refused.
- **The packs stay assemblies to a library.** Their sources do not join its compilation: eqc writes a module for each type
  a compilation's source declares and none for a pack, so there a pack's helper method would pass the fence that refuses
  it, and the page would fail in the browser with nothing said by the build.
- **A pack that was edited reaches the libraries that name its glyphs**, in a warm build as in a cold one.

A developer writes nothing new. eqc alone changes, and no public or developer surface moves.

## Capabilities

### Modified Capabilities

- `referenced-projects`: a glyph of an icon pack a library names is inlined as the app's own.
