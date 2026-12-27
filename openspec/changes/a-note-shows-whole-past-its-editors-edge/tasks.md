# Tasks

The code waits for #2806 (the browser's top layer) and for #1122 (the list of code actions), in that order of need: group 1
needs #1122 alone, group 3 needs both.

## 1. The room and the placement

- [ ] 1.1 `SurfaceRoom`, and `OnRoomChanged` on `CodeSurface` and `SheetSurface`, with their twins and the public API files
- [ ] 1.2 `CodeOffers` places against a room: the window for the side, the width, the rows and the documentation, and what is
      in sight for whether a line shows
- [ ] 1.3 `CodeEditor` and `Spreadsheet` keep the room, build again only while something shows, and pass the editor's own view
      until they are told one
- [ ] 1.4 The list and the panel hold whether they are drawn, and their commands ask it
- [ ] 1.5 Proof: each placement rule in .NET and in its twin, and the keys in both conventions, with the most plausible wrong
      version of each (the editor's view in place of the window, a hidden panel that keeps ↑)

## 2. Photon

- [ ] 2.1 The room told in every frame, from the surface's box, the clips around it and the window
- [ ] 2.2 The list and the notes emitted in the overlay pass, with their hit regions and their record as panels
- [ ] 2.3 Proof: a one-line editor shows each of the three whole, read from where each landed against the window; the same
      inside a dialog, inside a scroller, and over a field, a link and another editor that then take no press
- [ ] 2.4 A golden of the one-line editor with its list, looked at before it is recorded
- [ ] 2.5 Driven by hand in the macOS sample: the first frame a list shows in is the right one, and a page scrolled under it

## 3. The web

- [ ] 3.1 The room measured after the pass, and in every frame while something shows, and after a scroll or a resize while nothing does
- [ ] 3.2 The wrappers raised in the top layer, placed and followed, with the fallback where there is none
- [ ] 3.3 The server's realizer and the runtime agree on the wrappers (the parity net)
- [ ] 3.4 Proof in Chromium and in Firefox: the three notes of a one-line editor pressed point by point down their whole
      height, in a page, in a scroller, under a transform, and by a sheet's last row; what a reader is told of the list
- [ ] 3.5 A press, a hover and a release read in the size the surface is laid out at, under a scale (#2924), with the version
      that reads the screen's failing
- [ ] 3.6 The served runtime's delta and the page budgets, measured

## 4. Documentation

- [ ] 4.1 The wiki's Code Editor and Code Editor Internals pages in the five languages, under the version mark of the release
- [ ] 4.2 `docs/CODE-EDITOR-PLAN.md` §7, and the `RawAutocomplete` row of `docs/FLUTTER-PARITY.md`, which gives the surface's
      viewport as the price of our design and `CompositedTransformFollower` as Flutter's
- [ ] 4.3 One entry under `docs/ledger/`, and what equantic.tech says of the editor, searched
