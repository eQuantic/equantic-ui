# Proposal

Closes #1024 and #2924, two Bugs under #295 (Track I, the code editor's intelligence).

## Why

A `CodeEditor` draws its completion list, its hover card and its signature panel inside its own surface, and the scrollers
around that surface cut whatever leaves it. An editor of one line at its default height is 41 dp tall, and 12 dp of each of
the three show under its line. The keys they take still go to them: ↑ and ↓ walk the overloads of a panel nobody can read,
and the caret does not move. An editor that fills a short pane does the same near its top and its bottom, and so does a
`Spreadsheet` for the list and the hint of a formula typed in a cell near its edge.

## What Changes

- **What an editor offers and explains is drawn whole, past the editor's edge.** The list, the card and the panel stand over
  the page, in the window's own layer, and take the side of their line on which the **window** has room. The app writes
  nothing for it: a one-line `CodeEditor` shows a page of its list under its line.
- **The same holds for a sheet**: the list and the hint of a formula typed in a cell stand whole past the sheet's edge.
- **A note leaves with its line.** While the line it belongs to is out of sight, scrolled out of the editor or out of a
  scroller around the editor, the note is not drawn, and it comes back with the line.
- **What is not drawn takes no key.** ↑ and ↓ move the caret while no panel shows, and Enter breaks the line while no list
  does.
- **In a browser, a code editor and a sheet drawn scaled take the pointer where it is.** A press puts the caret where it
  lands, and the pointer resting on a word explains that word (#2924).

What a person sees change in an editor that already had room: a card on the first visible line stands above that line, over
what the page has there, where it used to turn under the line. VS Code does the same.

## Impact

- `eQuantic.UI.Primitives`: `CodeSurface.OnRoomChanged` and `SheetSurface.OnRoomChanged`, and `SurfaceRoom`, the value they
  are told. Additions only; nothing goes. No setting, no template and nothing of the developer surface moves.
- `eQuantic.UI.Components` and `eQuantic.UI.Spreadsheets`: `CodeOffers` places against the room it is handed.
- `eQuantic.UI.Code`: a list and a panel know whether they are drawn, and take no key while they are not.
- The web realizer and the runtime: the wrappers of the list and the notes are raised in the browser's top layer.
- Photon: the list and the notes are emitted in the overlay pass, over the page. No shell changes.
- eqc, the SDKs and the templates: nothing.

It stands on two changes that are not on `main` yet: the browser's top layer (#2806) and the list of code actions (#1122),
which adds a third list to the same placement code.

The rules it follows (`docs/PRINCIPLES.md`): written once and realized per target (4), since the placement stays in the
shared component and each realizer only reads boxes and draws; and how Flutter solves it (6). It bends none.
