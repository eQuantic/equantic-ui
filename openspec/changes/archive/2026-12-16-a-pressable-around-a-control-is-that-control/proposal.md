# Proposal

Closes #2319, a Bug under #2069, found by an axe pass over the dashboard sample's `/sheet`.

## Why

axe (4.14.1, through `@axe-core/playwright`) over all 33 routes of the dashboard sample, each the first document of a
fresh context, reported 178 findings on main. Two of the SDK's own were on every page or every grid:

- `nested-interactive` (serious), on all 33 routes: a `Menu` makes the icon button it is given open its panel by
  wrapping it in a `Pressable`, and since a `<button>` cannot hold one, the web made the wrapper a `span` with
  `role="button"` and `tabindex="0"` around the `<button>`. Two controls nested, two Tab stops for one thing. Photon
  announced the wrapper, named by the text inside it, which an icon button has none of: one button named "". The web
  harness read the wrapper too, named "" as well.
- `empty-table-header` (minor), on `/sheet`, `/sheet-goldens` and `/table`: the corner between a grid's two header bands
  was a column header with nothing in it.

The third the issue names, `aria-required-children` on a grid, is axe not applying `aria-owns`: since #1081 a row owns
its cells across the pinned band and the body's by `aria-owns`, which Chromium and VoiceOver build into rows. The markup
that holds them as rows is #2431. The rest of the findings are #2432 to #2437: four SDK rules, the landmark Feature and
the sample's own.

## What Changes

- A `Pressable` whose content IS one control, through the boxes and components that only hold it, lends that control its
  name and its state, on both web producers and on Photon. On the web the wrapper keeps the press, which the control's
  own click reaches as it bubbles, and takes no role and no place in the Tab order; the control carries the pressable's
  label, `aria-expanded` and `aria-pressed`, and an anchored panel's `aria-haspopup`, `aria-controls` and
  `aria-activedescendant`. On Photon the wrapper announces nothing of its own, and the control announces the wrapper's
  label and state under the wrapper's id, since the press, and the focus the host moves, are the wrapper's.
- The corner between a table's header bands keeps its place in its row as a cell: the `Spreadsheet`'s, and the
  dashboard sample's `/table`.
- An axe pass over every route of the dashboard runs as an e2e suite (`accessibility.spec.ts`), holding each route to
  exactly the rules it still fails, each with its reason and the issue that removes it.

For a developer: nothing to write. `Menu(IconButton(icon, "Help"), items)` is one button, "Help", that says whether its
menu shows, on every target.

## Parts reached

- The web: `lowering/interaction.ts`, `lowering/containers.ts` and `lowering/styles.ts`, and their C# twins in
  `WebLoweringVisitor.Interaction.cs` and `WebLoweringVisitor.Containers.cs`; the parity fixture, written by C#.
- Photon: `SemanticsVisitor.Interaction.cs`.
- `Spreadsheet.cs` and its transpiled twin, the sample's `TableScreen.cs`, and the e2e suite with its dependency.
