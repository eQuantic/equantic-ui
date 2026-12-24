# Tasks

## 1. One list of a theme's colours

- [ ] 1.1 `ThemeColors` (`src/eQuantic.UI.Web/ThemeColors.cs`): the ordered list of the colours a theme answers, the block a
  scope declares, the reverse map of a literal, and whether the theme states its scrollbars. `ThemeStylesheet` and
  `ThemeVarMap` read it. Its twin in `src/shared/theme-colors.ts`.
- [ ] 1.2 The stylesheet and the reverse map of `PhotonTheme` and `MaterialTheme` are byte for byte what they were, and a
  fixture both sides read pins the block of the two themes.
- [ ] 1.3 Checked against the real thing: the server's suite and the runtime's specs over the pinned fixtures.

## 2. The scope on the web

- [ ] 2.1 The server: the section's theme is the visitor's (`_section`), the scope on the child's element, the ink where no
  foreground is in effect, the scrollbars, and the atomizer's map by section.
- [ ] 2.2 The browser: the theme and the colours in effect as one ambient of the walk (`Section`), the scope written by rule so a component
  drawn again alone keeps it, and the bridge.
- [ ] 2.3 A state's foreground above a section (`--eq-ink`), on both sides.
- [ ] 2.4 `keepSectionValues` takes the section's block along.
- [ ] 2.5 A test that enumerates every node kind and proves that no parent writes a colour on its child's element.
- [ ] 2.6 Each wrong form fails a test: the page's map inside a section, a scope that skips a colour, an ink that wins over a
  foreground above, one class for two themes that differ only at More, a scope lost by a component drawn alone.
- [ ] 2.7 Checked against the real thing: a page with sections served, hydrated and read in Chromium and in Firefox, at
  Standard and More, light and dark (`tests/e2e`).

## 3. Photon

- [ ] 3.1 `EmitState` carries the section's theme and every painter that picks a colour reads it.
- [ ] 3.2 Tests at the three contrast levels, a foreground above a section, a field, a code and a sheet caret, the ring, a
  drawing, a pattern and a table's scrollbars.
- [ ] 3.3 Checked against the real thing: a section drawn by the engine's suite with real glyphs on this Mac.

## 4. Documentation

- [ ] 4.1 The wiki's WriteOnceComponents page in its five languages, under the mark of 0.3.0-preview.3.
- [ ] 4.2 A ledger entry for each issue, as files under `docs/ledger/`.
- [ ] 4.3 The company site (`../equantic-web`) searched for what the change alters.
- [ ] 4.4 The served runtime's size and the documents' recorded, and the cost of a page with ten sections measured.
