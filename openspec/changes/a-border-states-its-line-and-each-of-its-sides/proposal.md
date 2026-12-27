# Proposal

Closes #712, slice 7 of `docs/design-systems/2451-the-style-primitives-a-design-system-needs.md`, the plan of
feature #2451 of epic #1035 (the issue itself is a sub-issue of #203). It lands before the 1.0 tag by the owner's decision of 2026-12-21: it removes members
of `BoxStyle` and `StyleDiff`, contract records, which is free in preview and waits for a major afterwards. It was
designed together with slice 2 (#2482, `a-shadow-is-stated-as-its-author-states-it`) and lands after it.

## Why

A box's border is one width, one colour and one solid line, on the sides `BorderSides` names. Fluent 2's input is
one border whose bottom side has another colour, at a rounded corner. Carbon's file uploader and falei.pt's two
outlines are dashed. Material 3's outlined field states an outline of 1dp that is 3dp under focus, drawn by
a Compose modifier that only draws, so it takes no room. Figma, where a handoff's stroke is stated,
says where it sits: inside, centre or outside. None of these can be written today, and where a border is drawn on
some sides of a rounded box the two targets already differ: the web tapers the line around the corner, as CSS says,
and Photon cuts it square, a fence written on `BoxStyle.BorderSides` itself.

## What Changes

- **A border is one value.** `BoxStyle.Border` is a `Border`: four `BorderSide`s, each a width, a colour and a
  line (`BorderLine.Solid`, `Dashed` or `Dotted`), by start and end. `new Border(1, c)` is every side;
  `Border.Only(BorderSides.Bottom, 1, c)` is some; `new Border(start, top, end, bottom)` is each its own.
- **A border says where it sits and whether it takes room.** `Border.Align` is `Inside`, `Center` or `Outside` of
  the box's edge. `Border.Overlay` draws it over the box, with no room of its own, as Compose does; by default it
  keeps its room between the edge and the padding, as CSS, Flutter's `Container` and today's tree do.
- **A state's border replaces the box's and never moves layout.** `StyleDiff.Border` is the whole border under the
  state, drawn in the room the resting border keeps.
- **`BoxStyle.BorderWidth`, `.BorderColor` and `.BorderSides`, and `StyleDiff.BorderWidth` and `.BorderColor`,
  go.** The enum `BorderSides` stays, as what `Border.Only` takes.
- **A part's look states its border by role.** `PartStyle.Border` and `PartDiff.Border` (#2568) take a
  `ThemeBorder`, whose sides' colours are `ThemeColor`s; their `BorderWidth` and `BorderColor` go.
- **The web writes each side**, and an aligned or overlaid border as an outline, which takes no room.
- **Photon draws the border as CSS shapes it**: the band between the box's rounded rectangle and the one inside
  it, whose corners lose each side's width, so two sides of different widths meet in a smooth corner and a side
  that meets none tapers away; two colours meet on the line from the box's corner to the inner corner; dashes and
  dots follow the rule measured in the browser. The fence on `BorderSides` is lifted.
- **The migration**, one line each: `BorderWidth = 1, BorderColor = c` is `Border = new(1, c)`; with
  `BorderSides = BorderSides.Bottom` it is `Border = Border.Only(BorderSides.Bottom, 1, c)`; a state's
  `BorderColor = h` is `Border = new(1, h)`, the width said again.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `box-paint`: what a border is, where it sits, how its sides meet, and its lines.
- `box-layout`: the room a border takes.
- `interaction-states`: a state's border, and what a collapsed look may change of one.
- `theme-slots`: a part's look states its border.

## Impact

- **The vocabulary** (`eQuantic.UI.Primitives`): `Border`, `BorderSide`, `BorderLine`, `BorderAlign`, `BoxStyle`,
  `StyleDiff`, `Pinned.ScrolledBase`, and with #2568 `ThemeBorder`, `ThemeBorderSide`, `PartStyle`, `PartDiff`,
  `ButtonTheme.Default`. **`eQuantic.UI.Material`**: its recipes' outlines.
- **The components and the samples**: 142 `BorderWidth =` sites, 119 `BorderColor =` and 9 `BorderSides =` under
  `src` and `samples` (`rg`, 2026-12-21), and the consumers' own when they upgrade.
- **Layout**: `MeasureVisitor.InsetsOf` reads the border's room.
- **The web realizer and the runtime's twin**: a box's border declarations, a state's, the collapsed look's, a
  shape's hover stroke, and their twins.
- **eqc**: nothing new to translate. The transpiled pins and the component parity fixture are regenerated and
  their diffs read.
- **Photon**: `Sdf.cs` and `Sdf.slang` (regenerated outputs), a border command in the display list, the Reference
  backend, `EmitVisitor.Chrome`, the glide's border channel, the native collapsed look. No shell changes.
- **The email realizer**: each side's line and colour; an aligned or overlaid border is a line of its baseline.
- **The SDKs and the templates**: untouched.
- **Public surface**: moves, in `eQuantic.UI.Primitives` and `eQuantic.UI.Material` (contract) and in
  `eQuantic.UI.Native.Engine` (experimental). **Developer surface outside C#**: does not move.
- **Principles**: 4 (written once, realized per target), 5 (`Overlay` and `Align`, the frameworks' and the design
  tools' words, never `outline`), 6 (Flutter first: design, "Prior art"), 9 (the structural fix: the border's
  shape in the engine, where a clip per side squared the corner), 13 (the old shape goes). It bends none. It goes
  further than the plan's P7 in two places, both the owner's rule of 2026-12-21: a border states its alignment
  and whether it takes room, and a state's border is the whole border.
- **Depends on**: #2527 (on `main`), #2482 (the part look's twins and their convention, and the engine drawing a
  command only where it can paint), and #2568.
