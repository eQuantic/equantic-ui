# Tasks

## 1. One list of a theme's colours

- [x] 1.1 `ThemeColors` (`src/eQuantic.UI.Web/ThemeColors.cs`): the ordered list of the colours a theme answers, the block a
  scope declares, the reverse map of a literal, and whether the theme states its scrollbars. `ThemeStylesheet` and
  `ThemeVarMap` read it. Its twin in `src/shared/theme-colors.ts`.
- [x] 1.2 The stylesheet and the reverse map of `PhotonTheme` and `MaterialTheme` are byte for byte what they were, and a
  fixture both sides read pins the block of the two themes.
- [x] 1.3 Checked against the real thing: the server's suite and the runtime's specs over the pinned fixtures.

## 2. The scope on the web

- [x] 2.1 The server: the section's theme is the visitor's (`_section`), the scope on the child's element, the ink where no
  foreground is in effect, the scrollbars, and the atomizer's map by section.
- [x] 2.2 The browser: the theme and the colours in effect as one ambient of the walk (`Section`), the scope written by rule so a component
  drawn again alone keeps it, and the bridge.
- [x] 2.3 A state's foreground above a section (`--eq-ink`), on both sides.
- [x] 2.4 `keepSectionValues` takes the section's block along.
- [x] 2.5 A test that enumerates every node kind and proves that no parent writes a colour on its child's element.
- [x] 2.6 Each wrong form fails a test: the page's map inside a section, a scope that skips a colour, an ink that wins over a
  foreground above, one class for two themes that differ only at More, a scope lost by a component drawn alone.
- [x] 2.7 Checked against the real thing: a page with sections served, hydrated and read in Chromium and in Firefox, at
  Standard and More, light and dark (`tests/e2e`).

## 3. Photon

- [x] 3.1 `EmitState` carries the section's theme and every painter that picks a colour reads it.
- [x] 3.2 Tests at the three contrast levels, a foreground above a section, a field, a code and a sheet caret, the ring, a
  drawing, a pattern and a table's scrollbars.
- [ ] 3.3 Checked against the real thing: a section drawn by the engine's suite with real glyphs on this Mac.

## 4. Documentation

- [x] 4.1 The wiki's WriteOnceComponents page in its five languages, under the mark of 0.3.0-preview.3.
- [x] 4.2 A ledger entry for each issue, as files under `docs/ledger/`.
- [x] 4.3 The company site (`../equantic-web`) searched for what the change alters.
- [x] 4.4 The served runtime's size and the documents' recorded, and the cost of a page with ten sections measured.
