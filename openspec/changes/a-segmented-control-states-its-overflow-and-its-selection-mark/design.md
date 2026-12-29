# Design: a segmented control states what it does when its segments do not fit, and marks the selected one as its language does

Issue #814, slice 8 of #2452's plan. Written on 2026-12-26 against the branch
`feat/a-text-field-takes-every-parts-look-from-the-theme` at `582ad3786`. Nothing was built and no suite was run:
every claim about the tree names its file, every claim about another system names its page in "Sources", each read on
2026-12-26, and what nobody read or measured is marked so.

## Prior art

### Flutter (read: `segmented_button.dart`, `cupertino/sliding_segmented_control.dart`)

Two widgets for two languages. Material's `SegmentedButton` takes `segments`, `selected` (a set),
`multiSelectionEnabled`, `emptySelectionAllowed`, `showSelectedIcon` with a `selectedIcon`, a `direction`
(horizontal or vertical) and `expandedInsets`; its look is a `ButtonStyle` in `SegmentedButtonThemeData`. It has no
wrap and no overflow rule. Cupertino's `CupertinoSlidingSegmentedControl` is another widget with its numbers
written in it: a track with a radius of 9, a thumb with a radius of 7 that slides on a spring over 412 ms and
shrinks to 0.95 while pressed, separators of 1 between segments that fade beside the thumb, a minimum height of 28,
a label of 13 at weight 500, 600 when selected, and `proportionalWidth`.

What it costs: a second language is a second widget, and an app that changes language edits every call site. The
selected mark is the widget's, not a value.

### Jetpack Compose (read: `SegmentedButton.kt`, `ButtonGroup.kt`, the two token files)

`SingleChoiceSegmentedButtonRow(space = BorderWidth)` is a row with `Arrangement.spacedBy(-space)`,
`defaultMinSize(minHeight = 40.dp)` and `width(IntrinsicSize.Min)`, each segment weighted alike, so the segments
OVERLAP by the outline's width and share one line between them. Each takes its shape from its place:
`itemShape(index, count)` is the base shape for one segment, its start half for the first, its end half for the
last and a rectangle between. The selected or interacted one is placed above its neighbours
(`interactionZIndex`: the count of interactions, plus 5 when checked). `SegmentedButtonDefaults.Icon(active)` draws
a check of 18dp when selected, the label moving over by half of the icon and its 8dp spacing on an animation. The
content padding is 12dp at the start and the end.

`ButtonGroup` is the expressive generation: buttons 2dp apart (`ConnectedButtonGroupSmallTokens.BetweenSpace`,
`MeasurementTokens.Space25`), inner corners of 8dp, 4dp while pressed, the selected one fully round
(`SelectedInnerCornerCornerSizePercent = 50`), and an `overflowIndicator` that opens a menu for what does not fit.
Both are in Compose at this version, and neither file marks the segmented button deprecated.

Compose's page says of the count: "Multi-select button: Lets users choose between two and five items. For more
complex choices, or more than five items, use chips."

### Blazor and .NET MAUI

Neither has a segmented control of its own to read: MAUI's nearest is a `RadioButton` with a control template, and
Blazor styles with CSS. Fluent UI Blazor was not read.

### The other design systems

| System | When the segments do not fit | How the selected one is marked | Read in |
|---|---|---|---|
| Apple | "Aim for no more than about five to seven segments in a wide interface and no more than about five segments on iPhone"; "all segments are usually equal in width" | not published in the guidelines; Flutter's Cupertino widget draws a sliding thumb | `segmented-controls.json` |
| Ant Design | the label is cut: the item is `overflow: hidden` with `textEllipsis`; a `block` form fills the width and a `vertical` form stacks | `itemSelectedBg` on a thumb that moves over `trackBg`, with `trackPadding` | `segmented/style/index.ts` |
| Carbon (content switcher) | `white-space: nowrap`, `overflow: hidden`, `text-overflow: ellipsis` | the selected button filled with `$layer-selected-inverse` | `_content-switcher.scss` |
| Fluent 2 | a tab list, not a segmented control: not read for this | | |
| Polaris | none found: not read | | |

### What this design takes, and does better

The shape by place (Compose's `itemShape`), the overlap that makes a shared outline (Compose's negative spacing), the
selected mark as an icon (Flutter's `selectedIcon`, Compose's `Icon(active)`). And one component for every language:
a thumb over a track, joined segments and connected buttons are values of one slot, where Flutter has two widgets
and Compose two composables.

## The start, measured

- `SegmentedControl.Build` lays its segments in one `Row` inside a track of one height. With `Stretch` (the default)
  each segment is a `Flexible(…, 1)`; without it the row hugs. A label is `Text(…, maxLines: 1)`, and `Text.cs`
  says "truncation is shaping-time ellipsis".
- **The issue's first text says the control "scrolls sideways inside its box". The code does not scroll: it cuts.**
  And the plan and the issue call today's behaviour `Clip`; what is drawn is an ellipsis, and `Clip` is a paint
  member of `BoxStyle`.
- **The thumb is the selected segment's own box**: `Background = selected ? slot?.ThumbFill ?? theme.Surface : null`
  and `Elevation = selected ? … : 0`, with a transition of `StyleChannels.Colors | StyleChannels.Shadow` on
  `Motion.Press`. Nothing slides. The plan's C7 and the issue describe two anatomies, "a thumb that slides under it,
  or the segment itself filled"; the tree has the second, drawn to look like the first.
- The control is an `Adjustable` with `AdjustableRole.Radiogroup`, one tab stop, whose handler moves the choice by
  one and wraps at the ends; each segment is a `Pressable` with `PressableRole.Radio` and `Selected`.
- `FlexNode` has `Wrap` and `RunGap` (`src/eQuantic.UI.Primitives/Nodes/FlexNode.cs`). The plan measured Cura's five
  labels in a wrapping row 390 wide: tops 0, 0, 0, 34, 34, a box 68 tall.
- `Stepper` reads `SegmentedTheme` (`BorderWidth`, `BorderColor`, `IconSize`, `Controls`) and writes `Surface`,
  `SurfaceSubtle`, `TextPrimary`, `TextMuted`, the `Label` role and the disabled opacity.
- No slot record holds an `IconGlyph` today (`src/eQuantic.UI.Primitives/Theme`).
- The census names corners by `TopLeft`, `BottomLeft`: whether a corner follows the reading direction is not known
  here.

## Decisions

### D1. The slot: parts, and the looks laid over a segment

```csharp
public enum SegmentedOverflow { Truncate, Wrap, BreakLabel }

public sealed record SegmentedTheme
{
    public ControlsTheme? Controls { get; init; }        // the height and the padding per size, and #2570's look per size
    public SegmentedOverflow? Overflow { get; init; }
    public PartStyle? Track { get; init; }                // the box around the segments: its fill, border, shape and padding
    public PartStyle? Segment { get; init; }              // a segment at rest
    public PartStyle? Selected { get; init; }             // laid over a segment that is selected
    public PartStyle? First { get; init; }                // laid over the first segment, before Selected
    public PartStyle? Last { get; init; }                 // laid over the last
    public PartStyle? Only { get; init; }                 // laid over the one segment of a control that has one
    public float? Gap { get; init; }                      // between segments; below zero they overlap by it
    public float? RunGap { get; init; }                   // between the lines of a wrapped control
    public IconGlyph? SelectedGlyph { get; init; }        // the mark a selected segment shows before its content
    public PartStyle? SelectedMark { get; init; }         // its size, its ink, the gap to the content
    public StepperParts? Stepper { get; init; }           // Container, Button, Value
}
```

The order a segment's look is laid in: `Segment`, the size's look (#2570), its place (`First`, `Last` or `Only`),
then `Selected`. `Segment` and the size are laid layer by layer, the SDK's recipes, the theme's slot and the instance's
style, so an instance's segment is not undone by the theme's size. A size's corners are the track's, and a segment that
states none follows them inside the track's padding: a language with no track (a padding of 0) states its inner corners
per size there. The theme's own ladder is a button's, and gives a segment its type and icon size alone.
 So a language whose selected segment is fully round whatever its place (Material's connected group)
states the corners in `Selected`, and they win. Disabled is each part's `Disabled`, laid by the component when the
control is disabled: no opacity over the whole track.

`Inset`, `TrackFill`, `ThumbFill`, `ThumbElevation`, `TrackBorderWidth`, `TrackBorderColor`, `BorderWidth`,
`BorderColor` and `IconSize` go; the proposal has the line for each.

### D2. How the selected one is marked is values, not a set

The three marks the authors draw, in one anatomy:

| | `Track` | `Gap` | `Segment` | by place | `Selected` |
|---|---|---|---|---|---|
| A thumb over a track (Photon, Ant Design, Cura) | a fill, a padding of 3 (the lip), a radius | 0 | no fill | none | a fill, an elevation, the track's radius less the lip |
| Joined segments (Material 3) | nothing | -1 | a 1dp outline, a padding of 12 | `First` and `Last`: the outer corners fully round | a fill, an ink |
| Connected buttons (Material 3 expressive) | nothing | 2 | a fill, corners of 8, pressed 4 | `First` and `Last`: the outer corners fully round | fully round, a fill, an ink |

So the plan's `Selection` set is not written. What a set of values cannot say is a mark that MOVES: one thumb that
slides from the old choice to the new one (Apple's, by Flutter's Cupertino widget; Ant Design's). No language of
this slice draws one: Photon's handoff cross-fades the fill, and Material has no thumb. C7's own rule is that a set
gains a member when a language's specification needs one, in that language's slice of #2454, and adding one then is
additive. What this design records for that slice: with segments of equal width, one thumb box as wide as a segment
and translated by `Transform2D.FractionalTranslate(index, 0)` glides on the transform channel when a rebuild changes
the index, with what the vocabulary has today; segments of unequal width need the thumb placed where layout put a
sibling, which nothing can say yet.

### D3. What the control does when its segments do not fit: `Overflow`

- **`Truncate`**, today's and the default: one row, never wider than what holds it; with `Stretch` the segments share
  the width alike, and a label is one line cut with an ellipsis. Ant Design's and Carbon's rule.
- **`Wrap`**: every label is whole, on one line. The segments flow onto as many lines as they need inside the same
  track, `RunGap` apart; the track grows by lines; with `Stretch` the segments of a line share what that line has
  left, and without it they hug. `First` and `Last` are the first and the last of the control, not of a line: no
  author draws a joined control on two lines, so a brand that wraps states a look that needs no place. Cura's.

The name is `Truncate` and not the plan's `Clip`, by what the tree draws.

- **`BreakLabel`**, Material's by Compose's source (Open 3): a label that does not fit its segment breaks onto lines
  inside it, never cut; that segment grows, the others keep their height, and they are centred against the tallest.
  With `Stretch` the segments share the width alike, as under `Truncate`.

Under `Wrap` with `Stretch`, the segments of a line share what it has left, but never less than their own label: the
flex's share alone would cut a label in a segment that is narrower than it, so a segment's `Flexible` says it keeps
its content, a structure change of the vocabulary this slice adds (`Flexible.KeepsContent`, CSS
`min-width: max-content`; Photon's flex freezes such an item at its content and shares the rest, CSS Flexbox 9.7).

The keyboard and the roles do not change: one tab stop, a radio group of radios, the arrows moving the choice by one
in the order the segments were given and wrapping at the ends, on one line or several.

### D4. A flex's gap below zero overlaps its children

`SegmentedTheme.Gap = -1` is Compose's `Arrangement.spacedBy(-space)`: two outlines of 1dp drawn on the same
column are one line, the segments' centres stay where Compose puts them, and a segment's padding is its author's 12dp
from its own edge. The alternative, each segment drawing three sides, moves the centres by a third of a dp for three
segments and makes the padding 11.

A `Row` and a `Column` take a negative `Gap` on both targets: each child after the first starts that much before the
end of the one before it, and later children are drawn over earlier ones. On the web the row writes the gap as a
start margin on its children, since CSS's `gap` takes no negative length; on Photon it is the same arithmetic the
positive gap is. Measured: the web drew no gap for one, and Photon already overlapped.

### D5. The selected mark

`SelectedGlyph`, with `SelectedMark` for its size (18dp for Material), its ink and the gap to the content (8dp). The
mark's box is in every segment, nothing wide when not selected and the glyph and the gap wide when selected,
clipped, so the content is centred alone or with its mark, as Compose centres it, and the width glides on the
geometry channel where the look's transition names it (task 1.4 measures that a width a rebuild changes glides, as a
corner does since #2569). It is drawn before a `segmentBuilder`'s content too, and is excluded from the
accessibility tree: the radio already says it is selected. A theme that states no glyph draws none, which is every
pinned cell.

A segment's text changes its ink with the colour channel of the segment's transition and no other: the fill's and
the shadow's are its box's, so a label of the SDK's own theme glides as it did.

### D6. `Stepper`

`StepperParts` has `Container` (a fill, a border, a shape, and `Disabled`), `Button` (the two glyphs: an icon size,
an ink, its hover, press and `Disabled`) and `Value` (a type and an ink). `Stepper` writes none of them itself.
Material 3 has no stepper (no token file, no composable): `MaterialTheme` states one from its outlined text field's
container, as a kept entry with that reason, until #2454 says otherwise.

### D7. What each language states

**`PhotonTheme`**, what the controls draw today, `SegmentedTheme.Default`: `Overflow = Truncate`; `Track` on
`SurfaceSubtle` with a padding of 3 and the ladder's radius; `Segment` in the `Label` role at the ladder's size and
`TextSecondary`, with the press transition on colours and shadow; `Selected` on `Surface`, `TextPrimary`, elevation
1; `Gap = 0`; the stepper's container on `Surface` outlined in `BorderStrong`, its glyphs `Dense` and `TextMuted`
when disabled. A disabled part with no `Disabled` of its own dims its own fill and ink at the theme's disabled
opacity (`PartStyle`'s rule), where the control dimmed itself whole before: a disabled control's pixels move, no
default cell does. `docs/design/tokens.json` gains the recipes, held by `HandoffTokenPinTests`.

**`MaterialTheme`**, from `OutlinedSegmentedButtonTokens.kt` at 41.1.19 unless marked:

| | Value |
|---|---|
| Height | 40dp at every size |
| `Segment` | an outline of 1dp in `Outline`, drawn over the box; `LabelLarge` (14 on 20, 0.1, medium); `OnSurface`; a padding of 12dp at each end and 8dp above and below (Compose, `Button.kt`); the state layers of `StateLayerTokens.kt` in the content's ink, `Hover` 0.08, `Focus` 0.1 and `Pressed` 0.1, which Compose's indication draws; `Disabled`: the ink `OnSurface` at 0.38, the outline `OnSurface` at 0.12 |
| `First`, `Last`, `Only` | the outer corners fully round (`CornerFull`, Compose's `itemShape`, a radius of 999 here); the middle ones square |
| `Gap` | -1 (Compose's `space = BorderWidth`) |
| `Selected` | `SecondaryContainer`, `OnSecondaryContainer`, the same state layers in that ink over the container, which is kept while disabled (`disabledActiveContainerColor`) |
| `SelectedGlyph`, `SelectedMark` | a check, 18dp, 8dp from the label (Compose's `IconSpacing`), in the selected ink |
| `Overflow` | `BreakLabel` (Open 3) |

Not stated, because not read: the colours of a connected button group's buttons (their token file was not found
under the two names tried). `MaterialSegments.Connected` is therefore not in this
slice: the slot can state it, and its values are #1045's to read.

**Cura**: `Segmented = new SegmentedTheme { Overflow = SegmentedOverflow.Wrap }`, and its five filters show on a
390dp phone in two lines where its labels are 13, as at the SDK's small size. At the SDK's default size, a label of
15 with 16 about it, they take three lines (2, 2 and 1) on both targets.

## Gaps this found

| # | The gap | Evidence | The change | Where |
|---|---|---|---|---|
| G1 | A flex's children cannot overlap | Compose's `spacedBy(-space)`; CSS's `gap` | a negative `Gap` (D4) | this change, group 2, if 1.3 finds it missing |
| G2 | A corner is named by a physical side | the census's `CornerRadius.TopLeft`; Compose's `baseShape.start()` | `CornerRadii` stated from the start, mirrored by the web as `EdgeInsets` is | closed by this change (below) |
| G3 | A row's child cannot be drawn over a later sibling | Compose's `interactionZIndex` | a box states its layer among its siblings, and a state may raise it | not needed by Material, whose outline is one colour selected or not; proposed under #2451 for a handoff whose selected outline is another colour |
| G4 | A mark cannot slide from one segment to another of another width | D2 | a box placed where layout put a sibling | #2454's HIG slice |
| G5 | A slot holds no glyph | D5 | `IconGlyph` crosses in the theme's JSON as it crosses in a node | this change, group 3 |

## Measured

The start is the branch as cut, `6fb67b4f0`, whose committed pins are the baseline.

- **1.2, Compose's labels.** Read, not run (no Android toolchain): Open 3 says what the source says.
- **1.3, a `Row(gap: -1)`.** The web drew no gap: `gapValue` wrote one only above zero, and a wrapped row whose
  `RunGap` differed would have written an invalid negative length. Photon's flex arithmetic already took it, which
  `AGapBelowZeroOverlapsOnPhotonTests` shows with no change to the engine. The web takes it now as a start margin on
  each child after the first (`AGapBelowZeroOverlapsInTheBrowserTests`, left to right and right to left).
- **1.4, a width a rebuild changes.** It glides on both: Photon's layout glides a fixed width under
  `StyleChannels.Size` (`TheMarksWidth_Glides_WhereItsLookSaysSo`: half way at 50 of 100 ms), and the web writes
  `transition: width` for that channel.
- **1.5, corners and direction.** Physical on both: `CornerRadii` was `TopLeft`, `TopRight`, `BottomRight`,
  `BottomLeft`, and `border-radius` read them as written. Material's first and last segments cannot be drawn right
  to left with that, so the four are stated from the start now (`TopStart`, `TopEnd`, `BottomEnd`, `BottomStart`),
  and the web writes a corner that differs from the one across by the direction's sign (`--eq-inline`). Photon draws
  no right to left (nothing of it mirrors, `EdgeInsets` included), so there the start is the left
  (`MaterialsSegments_AreJoined…` of `ASegmentedControlInTheBrowserTests`, both directions).
- **1.6, a hugging control wider than what holds it.** Photon cut it within: a row gives back what overflows it from
  every item. The web drew it 673 wide in 390, in a browser: a flex item keeps its `min-content`, which for a label of
  one line is all of it, and the wrapper a radio group hugs with takes its child's `min-content` too. A hugging
  control states both halves now: its segments are `Flexible` of weight zero, which gives width back and takes no
  share, and the track and the segments are capped at what holds them (`MaxWidth = SizeValue.Fill`), which the
  wrapper takes from its child. No realizer changes, and a stretching control's classes do not move
  (`AHuggingControlWiderThanWhatHoldsIt_IsCutWithinIt`, on both targets).
- **1.7, a glyph in a slot.** `ThemeBridge` had no form for an `IconGlyph` and threw; it writes one now, and the twin
  reads it (`ThemeSlotsTests`).

**This change closes G2.** `CornerRadii` named its corners `TopLeft`, `TopRight`, `BottomRight` and `BottomLeft`, so a
corner stayed on its side in either direction, and Material's joined row could not be drawn right to left: the first
segment, which is on the right there, was rounded on its left. The corners are stated from the start of the line now
(`TopStart`, `TopEnd`, `BottomEnd`, `BottomStart`), with no second member beside them (preview), and the web writes a
corner that differs from the one across by the direction's sign, `--eq-inline`, in one `border-radius`, so the states'
and the collapsed look's corners mirror with it. Corners alike across are written as before, so no existing class
moves. Photon draws no right to left (`EdgeInsets` does not mirror there either), so its start is the left.

## Each target, and what holds it

| | The web | Photon | Email | The guard |
|---|---|---|---|---|
| Parts and looks by place | a part look becomes a `BoxStyle` | read directly | read directly | the census: no line for `SegmentedControl` or `Stepper` but kept ones; `ThemeSlotsTests` |
| `Wrap` | the row wraps, as it can | the same | one row | a cross-pin of Cura's five segments at 390: their tops and the track's height on both targets; the arrows reach all five |
| A negative gap | a start margin | the flex's arithmetic | a fence | a cross-pin of three segments' rectangles with `Gap = -1` |
| Material's control | | | | one golden both targets are compared with: three segments at rest, the middle one selected, hovered, pressed and disabled, with a pixel asserted on each seam, each outer corner and the check; the same screen in Compose beside it |
| Roles and keys | | | | the accessibility tree and the arrow keys of the control under `Truncate` and `Wrap`, equal on both targets and to today's |

**What a target itself cannot do.** Nothing new.

## The surface that moves

The proposal's Impact lists every line. Beside the C#: `shared/theme-slots.ts`, `shared/theme-bridge.ts`, the
generated enum unions (`SegmentedOverflow`), `EnumValueAbiTests`' baseline, the bridge's pinned JSON,
`docs/design/tokens.json`, the served runtime's delta. Under `PhotonTheme` the variant matrix and the transpiled pins
do not move.

## Open, the owner's

1. **No `Selection` set in this slice** (D2), against the issue's done-when. Decided 2026-12-26, as recommended: the
   three marks are values, and the member a sliding thumb needs arrives with the HIG.
2. **`Truncate` for the plan's `Clip`**. Decided 2026-12-26, as recommended.
3. **Material's rule when labels do not fit**. Settled 2026-12-26 by the source, not run (no Android toolchain on the
   machine that did it). `SegmentedButton.kt` gives each segment `Modifier.weight(1f)` and
   `defaultMinSize(minWidth = ButtonDefaults.MinWidth, minHeight = ButtonDefaults.MinHeight)` and no height, the row
   `defaultMinSize(minHeight = 40.dp)` and `verticalAlignment = Alignment.CenterVertically`, and measures the label
   with the segment's width; `Text.kt`'s defaults are `overflow = TextOverflow.Clip`, `softWrap = true` and
   `maxLines = Int.MAX_VALUE`. So a label that does not fit is neither cut nor ellipsed: it breaks onto lines inside
   its segment, that segment grows, and the others keep their height, centred. The set gains `BreakLabel` in this
   slice and `MaterialTheme` states it. What the source does not settle, and nobody measured: the row's
   `width(IntrinsicSize.Min)`, which sizes Compose's row to the longest word of its labels; how wide the control is
   stays `Stretch`'s to say.
4. **`Stepper` in this slice**, with its census lines retagged from `#815`. Decided 2026-12-26, as recommended.
5. **The estimate**: 8 points (the plan says 5): the slot, the looks by place, the negative gap, the mark, the
   stepper and two themes. Decided 2026-12-26, as recommended. G2 turned out physical (see "Measured"), and is done
   here, since task 6.2 cannot be drawn right to left without it.
6. **Several choices at once** (Material's multi-select row, macOS's): not in this slice, and not in the catalog.
   Decided 2026-12-26, as recommended: a story of #2454, since it changes the control's signature and its roles.
7. **The names**: `SegmentedOverflow`, `Truncate`, `Wrap`, `First`, `Last`, `Only`, `SelectedGlyph`, `SelectedMark`,
   `StepperParts`. Decided 2026-12-26, as recommended.

## Sources, each read on 2026-12-26

- Compose Material 3 at `androidx-main`, tokens version 41.1.19, under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/>:
  `tokens/OutlinedSegmentedButtonTokens.kt`, `tokens/ConnectedButtonGroupSmallTokens.kt`,
  `tokens/MeasurementTokens.kt`, `tokens/ShapeTokens.kt`, `tokens/TypeScaleTokens.kt`, `SegmentedButton.kt`,
  `ButtonGroup.kt`
- Compose, segmented buttons: <https://developer.android.com/develop/ui/compose/components/segmented-button>
- Flutter at `master`: <https://raw.githubusercontent.com/flutter/flutter/master/packages/flutter/lib/src/material/segmented_button.dart>,
  <https://raw.githubusercontent.com/flutter/flutter/master/packages/flutter/lib/src/cupertino/sliding_segmented_control.dart>
- Apple: <https://developer.apple.com/tutorials/data/design/human-interface-guidelines/segmented-controls.json>
- Ant Design: <https://raw.githubusercontent.com/ant-design/ant-design/master/components/segmented/style/index.ts>
- Carbon: <https://raw.githubusercontent.com/carbon-design-system/carbon/main/packages/styles/scss/components/content-switcher/_content-switcher.scss>

Not read: <https://m3.material.io> (it needs a script to show a page), so nothing here says that connected button
groups replace segmented buttons; `tokens/ButtonGroupSmallTokens.kt`, `tokens/ToggleButtonTokens.kt` and
`tokens/TonalToggleButtonTokens.kt` (404 each); UIKit's rule for a label that does not fit; Fluent's and Polaris's
nearest controls; how Flutter's `SegmentedButton` lays out segments wider than its parent.
