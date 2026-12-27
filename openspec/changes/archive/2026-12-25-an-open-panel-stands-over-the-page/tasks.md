# Tasks

## 1. The rule

- [x] 1.1 `PanelPlacement` in the vocabulary, in a folder the runtime transpiles, with its public API declared
- [x] 1.2 The browser imports its twin in place of the copy `anchor-inset.ts` held (`SharedComponentTranspilationTests`)

## 2. Photon

- [x] 2.1 Tests first: `AnAnchoredPanelOpensWhereItHasRoomTests`, which fail over the realizer as it was
- [x] 2.2 `AnchoredPanel` places the laid-out panel, cuts the box that draws it and registers its scroll, and `PanelRow`
      brings the active option into view

## 3. The web

- [x] 3.1 Tests first: `anchor-panels.spec.ts`, over the same window and the same numbers as Photon's
- [x] 3.2 `dom/top-layer.ts` raises an element and puts it back, and the theme's sheet takes back what a browser gives it
- [x] 3.3 `dom/anchor-panels.ts` raises and places the open panels after each write and in the frame their anchor moves, and
      a hover-revealed one as it shows
- [x] 3.4 A closed panel takes no room in its scroller, and a panel's shadow is cut by nothing
- [x] 3.5 Real browsers: `anchored-panels.spec.ts` in windows where a menu fits, turns and is cut, and
      `panels-over-the-page.spec.ts` in everything that cut a menu, a list and a hint, and `panels-and-what-opens-after.spec.ts`
      among what opens, closes and scrolls while a panel is open, in Chromium and in Firefox: over the
      runtime as it was, each scene that cuts fails

## 4. Documentation and archive

- [x] 4.1 The members' documentation, `docs/FLUTTER-PARITY.md`, the handoff audit, the ledger and the wiki's
      Layout, Links and Overlays page in its five languages
- [x] 4.2 `../equantic-web` searched for what the change alters
- [x] 4.3 Archive this change in its pull request
