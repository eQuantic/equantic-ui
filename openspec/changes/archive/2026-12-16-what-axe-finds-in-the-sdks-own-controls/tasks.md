# Tasks

## 1. Measured on main

- [x] 1.1 axe over the dashboard's routes (#2319's pass): `button-name` on `/`, the six selection checkboxes of its
      table among its seven nodes; `scrollable-region-focusable` on `/desk`, `/i18n` and `/rows`; `aria-hidden-focus`
      (two folds) and `color-contrast` (a type name at 3.63:1 on an inserted word) on `/diff`
- [x] 1.2 The same on Photon: the selection checkboxes read with no name, a scroll view of words took no focus stop, and
      the folds drawn in a diff's text were stops inside each side

## 2. The fixes

- [x] 2.1 `Checkbox.Label`, and the table's selection column named in the culture's words (`SdkStrings.SelectAllRows`,
      `SdkStrings.SelectRow`), on both targets
- [x] 2.2 A scroll view with nothing focusable is a Tab stop (`tabindex="0"` on both web producers, a `FocusStop` with
      its `Scroller` on Photon), decided from the tree on both, and the host scrolls a focused one by its keys
      (`ScrollByKey`)
- [x] 2.3 What a code surface draws takes no Tab stop: `tabindex="-1"` under its `aria-hidden` on both web producers,
      its stops suppressed on Photon
- [x] 2.4 A changed word is drawn in the theme's primary text (`CodeDecoration.Ink`, split into runs by `CodeBlock`),
      on a wash of 0.2 (`CodeDiff.WordAlpha`, from 0.3)

## 3. Held

- [x] 3.1 `ATablesSelectionCheckboxesAreNamedTests`, `AScrollViewWithNothingToFocusIsAStopTests`,
      `WhatACodeSurfaceDrawsTakesNoTabStopTests` and `AChangedWordReadsInEveryThemeTests`: 19 of 19 pass with the fixes.
      With each fix's behaviour taken out, and the wash back at 0.3, 16 fail. The three that pass either way hold what
      main already did: a `Checkbox` given a name, Photon's theme, and a scroll view holding a control
- [x] 3.2 The least contrast of the primary text on a changed word, over added and removed, light and dark, Standard
      and More: Material 4.85, from a red seed 4.92, a green 4.94, a violet 4.91, Photon 8.47. At 0.25 Material reads
      4.38, at 0.3 4.01
- [x] 3.3 The transpiled twins, the SDK strings and the parity fixture regenerated, and the runtime's parity and
      lowering specs pass on them
- [x] 3.4 `accessibility.spec.ts` holds `/desk`, `/i18n`, `/rows` and `/diff` to the layout's known rules alone, read
      in a browser twice in a row. `/` keeps one `button-name`, the sample's payout receipts switch, drawn beside its
      words rather than named by them, known under #2437

## 4. Documentation

- [x] 4.1 The wiki's ListsAndData (the scroll view's stop, the table's checkboxes) and CodeEditor (the changed word, the
      folds) pages, in all five languages
- [x] 4.2 The ledger entry, and the dashboard's code diff picture in the README taken again
