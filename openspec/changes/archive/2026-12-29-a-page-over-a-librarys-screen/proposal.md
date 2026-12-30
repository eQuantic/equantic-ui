# Proposal

Closes #3346 and #3347, two Bugs under #3142.

## Why

An app kept its screens in a library and declared the pages over them in each host, with a navigation that is a rail on a
computer and a bar on a phone. Two things went wrong on the first page that carried data and had a bookmark.

- **The page threw as it hydrated** (#3346). A page's module says what each value it carries is made of, the ones it inherits
  among them, and wrote `{ _shown: Entry }` for a field of the library's base. It imported no `Entry`, because a name is taken
  for a module of a referenced project only where the module's own syntax names the type, and a base's private field is in
  another file. The build said nothing.
- **A page opened at a bookmark stayed at its start** (#3347). The room a bookmark keeps is the height of the tallest
  chrome pinned at the top of the window. The rail is one, as tall as the window, so the bookmark kept a window of room.

## Prior art

- **Flutter**, for the bookmark. `RenderViewportBase.getOffsetToReveal` leaves out what pinned slivers cover, and asks only
  the slivers that come before the target in the same viewport (`maxScrollObstructionExtentBefore`). A `NavigationRail` is
  beside the viewport and obstructs nothing. The web has no such order to ask, since a pinned element and its target can be
  anywhere in the page, so the question is asked of where each is drawn: whether they share a column.
- **CSS** leaves the number to the author, in `scroll-padding` and `scroll-margin`. This SDK measures it.
- **Dart** imports a library whole, and a source generator of **.NET** writes the full name of a type, so neither has the
  first defect.

## What Changes

- **A module imports what its writers wrote.** The record of each type a writer writes, by its symbol, is there since #830
  and decides what an import means. It now decides whether there is one too, beside what the syntax names.
- **Chrome that stands beside every bookmark keeps no room above them**, nor does the chrome a bookmark is inside of. A
  header over a bookmark's column keeps what it kept.

## Impact

- `ReferencedNames` in `src/eQuantic.UI.Compiler`, and the emitters that ask it.
- `sticky-offset.ts` in the runtime; the class a bookmark carries is written in one place, `bookmark-target.ts`.
- `tests/HydrationSite`: `/chapters/beside`, which `tests/e2e` reads.
- No public API moves, and no text of a module that hydrated before.
- `openspec/specs/links`, `openspec/specs/module-imports`.
