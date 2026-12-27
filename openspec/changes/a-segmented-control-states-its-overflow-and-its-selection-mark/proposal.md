# Proposal

Closes #814, slice 8 of `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`, a sub-issue of
feature #2452 of epic #1035. It lands before the 1.0 tag by the owner's decision of 2026-12-21: it removes members of
`SegmentedTheme`, a contract record. It lands after #712 (a border by side), #2569 (a state's corners) and #2570 (a
size's look, and `SegmentedControl`'s nullable `size`), and on its own, beside #815.

## Why

A segmented control is one row in a box of one height, and writes most of its look itself. Measured on the branch as
cut (`582ad3786`, `src/eQuantic.UI.Components/SegmentedControl.cs`):

- its segments share the row's width, and a label that does not fit its share is cut with an ellipsis
  (`Text(…, maxLines: 1)`, whose truncation is "shaping-time ellipsis"). Nothing states that, and nothing can ask
  for anything else. Cura's five filters on a 390dp phone are five cut labels where its design breaks them onto a
  second line inside the same box;
- the selected segment is the segment's own box, filled (`Background = selected ? slot?.ThumbFill ?? theme.Surface`)
  and raised by an elevation, on a track of one fill. Every segment has the same corners;
- it writes `TextPrimary` and `TextSecondary`, the `Label` role, a transition of 100 ms and the theme's disabled
  opacity over the whole track. The census lists 18 lines for `SegmentedControl`, 13 for `Stepper` (tagged `#815`)
  and 8 dead rungs of the slot's ladder.

Material 3's segmented button, read on 2026-12-26 in `OutlinedSegmentedButtonTokens.kt` at version 41.1.19 and in
Compose's `SegmentedButton.kt`: 40dp high, each segment its own outlined container of 1dp in `Outline`, overlapping
its neighbour by that 1dp, the first and the last with the outer corners fully round and the middle ones square, the
selected one filled in `SecondaryContainer` with an 18dp check before its label, a disabled label at 0.38 and a
disabled outline at 0.12. Its connected button group (`ConnectedButtonGroupSmallTokens.kt`) puts 2dp between the
buttons, rounds their inner corners by 8dp, 4dp while pressed, and makes the selected one fully round. No author
read wraps the segments: Apple caps the count ("no more than about five segments on iPhone"), Ant Design and Carbon
cut the label with an ellipsis.

## What Changes

- **A segmented control states what it does when its segments do not fit.** `SegmentedTheme.Overflow` is `Truncate`
  (today's: one row, each label cut to its share), `Wrap` (every label whole, the segments on as many lines as they
  need inside the same track) or `BreakLabel` (a label breaks onto lines inside its segment, which grows alone,
  Material's by Compose's source). The arrows move through every segment in order, whatever line it is on.
- **A `Flexible` can keep its content** (`KeepsContent`, CSS `min-width: max-content`), so the wrapped segments of a
  line share its room and none is cut.
- **A corner is stated from the start** (`CornerRadii.TopStart`, `TopEnd`, `BottomEnd`, `BottomStart`), and the web
  mirrors the corners that differ across, without which a joined control cannot be drawn right to left (G2).
- **Every part's look is the theme's**: `Track`, `Segment`, and the looks laid over a segment: `Selected`, and
  `First`, `Last` and `Only` by its place. Hover, focus, press and disabled are each part's diffs.
- **How the selected segment is marked is those values.** A thumb over a track (Photon's, Ant's), joined segments
  that share an outline (Material's) and connected buttons with a gap (Material's expressive group) are one anatomy
  with other values: a track that has a fill or none, a gap that is positive, zero or negative, a shape by place, a
  selected look. So there is no `Selection` set in this slice; the issue asked for one.
- **A row's children overlap.** `SegmentedTheme.Gap` may be negative: the segments overlap by it, which is how a
  shared outline is one line wide. A flex's gap takes a negative number on both targets.
- **A selected segment shows a mark where its language has one.** `SegmentedTheme.SelectedGlyph`, with the part
  `SelectedMark`: Material's check.
- **`Stepper`'s parts are the theme's**: its container, its two buttons and its value, in `SegmentedTheme.Stepper`.
- **`PhotonTheme` states what the controls drew**, with `Overflow = Truncate`, and a disabled control dims each part
  where it dimmed itself whole. **`MaterialTheme` states Material's segmented button** from its token file, with
  `BreakLabel`.
- **The migration**, one line each: `TrackFill = c` is `Track = new PartStyle { Background = c }`; `Inset = n` is
  the track's `Padding`; `TrackBorderWidth` and `TrackBorderColor` are the track's `Border`; `ThumbFill` and
  `ThumbElevation` are `Selected`'s `Background` and `Elevation`; `BorderWidth`, `BorderColor` and `IconSize` are
  `Stepper`'s container's `Border` and its button's `IconSize`. An app that states no segmented slot writes nothing.
  Cura writes `Segmented = new SegmentedTheme { Overflow = SegmentedOverflow.Wrap }`.

What changes for an app on `MaterialTheme`, each towards Google's own: the segments are joined containers with
round ends where they were a track with a thumb, the selected one is `SecondaryContainer` with a check, and a
disabled control dims its labels to 0.38 and its outline to 0.12.

## Capabilities

### New Capabilities

- `corner-radii`: a corner is stated from the start of the line.

### Modified Capabilities

- `theme-slots`: the segmented slot as parts, an overflow and looks by place; Material's segmented button.
- `transpiler-vocabulary-values`: the corners' names in an example.
- `flex-layout`: a gap below zero overlaps a flex's children.
- `adjustable-keyboard`: the arrows reach every segment of a wrapped control.
- `catalog-look`: the family's baseline holds only kept entries for the two components.

## Impact

- **Public surface** (`eQuantic.UI.Primitives`): arrive `SegmentedOverflow`, `SegmentedTheme.Overflow`, `.Track`,
  `.Segment`, `.Selected`, `.First`, `.Last`, `.Only`, `.Gap`, `.RunGap`, `.SelectedGlyph`, `.SelectedMark`,
  `.Stepper`, `StepperParts`. `*REMOVED*`: `SegmentedTheme.Inset`, `.TrackFill`, `.ThumbFill`, `.ThumbElevation`,
  `.TrackBorderWidth`, `.TrackBorderColor`, `.BorderWidth`, `.BorderColor`, `.IconSize`. `Flexible` gains a
  constructor parameter and `KeepsContent`, and its factory the parameter. `CornerRadii`'s four members are renamed
  from the start.
- **Realizers**: a negative gap in the web realizer and its TypeScript twin (Photon drew it already);
  `KeepsContent` in the web realizer, its twin and Photon's flex layout; the corners' mirroring in the web realizer
  and its twin. The theme bridge writes an `IconGlyph`.
- **The developer surface outside C#**: nothing.
- **Pins**: under `PhotonTheme` no pinned cell moves. `ThemeBridgeTests`' and `ThemeSlotsTests`' pins move by the
  slot's new shape; `docs/design/tokens.json` gains the recipes.
- **Principles**: `docs/PRINCIPLES.md` section 3.10, section 6 and "no member survives to keep an old shape alive".
  It bends none.
