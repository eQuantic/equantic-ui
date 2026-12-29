# Design

Slice 6 of `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md` (#2572), on the 1.0 path by the
owner's decision of 2026-12-21: it folds the loose members of four slot records, contract records, into part looks.
It is the first family slice, so the test of every decision is double: can Material 3's icon buttons, checkbox,
radio button, switch, slider, chips and progress indicators each be written exactly as Google states them, as values,
beside Fluent 2's and Photon's own; and is the shape one the six family slices after it only fill.

It is written on #2570 (`a-controls-size-states-its-whole-look`): a size's look, the default size and the ladder's
outline width are that change's, and are named here as given. Every claim about the tree names the file or the
command that shows it, read on `4dedb1413`. Every claim about a design system or a framework names the page it was read
on, in "Sources", each read on 2026-12-26 unless it says otherwise. No build and no test was run.

## Prior art

**Flutter.** Each of these components has a theme of nullable members, and each a different shape for the same
ideas. `CheckboxThemeData` states `fillColor`, `checkColor` and `overlayColor` as functions of the states, a `shape`
and a `side`. `SwitchThemeData` states `thumbColor`, `trackColor`, `trackOutlineColor` and `trackOutlineWidth` by
state, and NOT the thumb's size: Material's three handle sizes are getters of a private class of `switch.dart`
(`activeThumbRadius => 24.0 / 2`, `inactiveThumbRadius => 16.0 / 2`, `pressedThumbRadius => 28.0 / 2`), so a theme
cannot move them. `SliderThemeData` took the opposite road: its thumb, track, tick mark and value indicator are
`SliderComponentShape`, `SliderTrackShape` and their siblings, classes that paint, beside a late `thumbSize` by
state and a `trackGap`. `ProgressIndicatorThemeData` states `trackGap`, `stopIndicatorColor` and
`stopIndicatorRadius`, and a flag, `year2023`, "when true … will use the 2023 Material Design 3 appearance", which is
how one widget draws two anatomies. `IconButtonThemeData` is one `ButtonStyle`. It got there component by component,
over years. It costs four vocabularies for a state (a function per member, a painter class, a member per state, a
flag), a handle whose size the theme cannot say, and nothing that fails when a widget writes a colour its theme
cannot reach.

**Jetpack Compose's Material 3.** The token files are internal, and each component offers a `…Defaults` object of
functions (`CheckboxDefaults.colors`, `IconButtonDefaults.smallContainerSize(widthOption)`). Its geometry is the
source of two anatomies this design takes as the general ones. A switch's thumb is placed by its CENTRE: the centre
rests half the track's height from an end (`minCenterX = SwitchHeight / 2`) and travels the width less the height
(`thumbTravelPx = SwitchWidth - SwitchHeight`), whatever the thumb's size. And the checkbox, the radio button and the
switch's handle each draw an UNBOUNDED ripple of a stated radius about the mark (`ripple(bounded = false, radius =
CheckboxTokens.StateLayerSize / 2)`): the state layer is a part of its own, 40dp across around a box of 18.

**SwiftUI.** A toggle's look is code: a `ToggleStyle` implements `makeBody(configuration:)`, and the configuration
hands it "the label and a binding to the toggle state". The built-in styles are named (`switch`, `button`), and
chosen for a hierarchy with `toggleStyle(_:)`. No size, colour or number of a system toggle is published.

**.NET MAUI.** One colour per control, and the platform's own drawing: a `CheckBox` has `Color`, a `Switch`
`OnColor` and `ThumbColor` and the visual states `On` and `Off`, a `Slider` `MinimumTrackColor`,
`MaximumTrackColor` and a `ThumbImageSource`. No part's size, no shape, no state's look beyond those.

**Blazor.** Microsoft's Fluent UI for Blazor hands a web component its `Size` and `Shape` (`FluentCheckbox`:
`CheckboxSize`, `CheckboxShape`; `FluentSlider`: `SliderSize`) and a `Width` typed `string`; what each draws is the
component's stylesheet.

**Fluent 2** (Fluent UI React v9) states each control as custom properties per condition: a checkbox's indicator
is 16px, or 20px at `large`, its `checked` look a brand fill and its `mixed` look a brand STROKE with no fill, each
with its own hover and pressed, and `disabled` three neutral tokens. Its switch's thumb only moves
(`transitionProperty: 'transform'`). A slider is 16px or 20px of thumb on a rail of 2px or 4px, a progress bar 2px or
4px thick.

What they agree on, and what decides this design: **a control is parts, each part has a look, and what the control
IS (selected, mixed, in error, a toggle that is off) changes the look of several parts at once.** Material's files
are named that way (`SelectedHandleColor`, `UnselectedTrackOutlineColor`, `SelectedErrorContainerColor`). What this
design does better than each: one shape for every family (a part is a `PartStyle`, a condition a set of them laid
over), sizes a theme can state (the handle's three), an anatomy a language chooses as a value (where Flutter has a
flag named after a year), and the census, which fails when one of these components writes a look.

## The start, measured

- The family's slots hold 54 members (`IconButtonTheme` 8, `SelectionControlsTheme` 22, `ChipTheme` 15,
  `ProgressTheme` 9; counted from the files), every one a number, a colour or a step.
- The census lists 147 entries for the family (`buttons-selection-and-progress.baseline.txt`): 83 looks no slot
  moves, one of them `kept:`, and 64 members that move nothing, 62 of those the rungs of `ChipTheme.Controls` (34) and
  `IconButtonTheme.Controls` (28), which nest a whole ladder to read one height.
- What a kind draws is a switch in the component: `IconButton.Build` decides five things by `IconButtonKind`
  (fill, tint, pressed fill, hover fill, outline), `Chip.Build` six by `ChipKind` and `Selected`.
- A selected, a disabled and an error look are written in the components: `Checkbox` fills with
  `Colors(Primary).Base` and draws its error outline in `Colors(Destructive).Base`; `Switch` paints
  `theme.BorderStrong` when off; `Slider` swaps its fill for `theme.BorderStrong` and dims the whole control.
- No selection control states a hover or a pressed look at all (`Checkbox.cs`, `RadioGroup.cs`, `Switch.cs`: no
  `Hover`, no `Pressed`).
- A switch's handle is one size, placed by an inset from the track's edge (`Positioned(top: inset, start: inset)`).
  Its travel is `width - knob - inset * 2`, which is the width less the height under both shipped themes (52 − 26 − 6
  and 52 − 24 − 8 are 20, as 52 − 32).
- Two of Photon's own looks cannot be said by a `ThemeColor`: a tonal icon button's hover is
  `primary.Subtle.MidpointWith(tonalPress)`, and a selected chip's is `primary.Subtle.MidpointWith(primary.Base)`.
- `IconButtonKind` and `ChipKind` are declared in `eQuantic.UI.Components`, where the slot records, in
  `eQuantic.UI.Primitives`, cannot name them.
- `MaterialTheme` states this family from an older Material: a slider of a 4dp track under a 20dp handle, an icon
  button whose other sizes are Photon's, a switch with one handle of 24, and four notes that its 18dp icons are drawn
  at 20.

## What Material states, and the shape that holds it

Each file read whole at 41.1.19. The colour names are Material's; `MaterialColors` maps most onto the vocabulary's
roles, and three have none (`SurfaceContainerHighest`, `SurfaceContainer`, `InverseSurface`), which the theme hands
as tokens of its own scheme until #2450's surfaces by level name them.

**Icon buttons** (four kinds, five sizes). Heights 32, 40, 56, 96, 136; icons 20, 24, 24, 32, 40; the outline 1, 1,
1, 2, 3; the shapes of the button's sizes (round full; pressed small, small, medium, large, large; selected round
medium, medium, large, extra large, extra large). The uniform width is the height; the narrow one 28, 32, 48, 64,
104 and the wide one 40, 52, 72, 128, 184 (the icon and its two spaces, from each size's `Narrow…` and `Wide…Space`).
Compose's default is the small one (`IconButtonDefaults.smallContainerSize()`). A toggle has THREE looks per kind:

| Kind | Plain | A toggle, off | A toggle, on |
|---|---|---|---|
| standard | icon `OnSurfaceVariant` | the same | icon `Primary` |
| filled | `Primary`, icon `OnPrimary` | `SurfaceContainer`, icon `OnSurfaceVariant` | `Primary`, icon `OnPrimary` |
| filled tonal | `SecondaryContainer`, icon `OnSecondaryContainer` | the same | `Secondary`, icon `OnSecondary` |
| outlined | outline `OutlineVariant`, icon `OnSurfaceVariant` | the same | `InverseSurface`, icon `InverseOnSurface` |

Disabled: the icon `OnSurface` at 0.38, a container `OnSurface` at 0.1.

**Checkbox.** A box of 18 with a corner of 2 and an icon of 18. Unselected: an outline of 2 in `OnSurfaceVariant`,
`OnSurface` under hover, focus and press. Selected: `Primary`, icon `OnPrimary`, no outline. Error: the outline
`Error`; selected and in error, the container `Error` and the icon `OnError`. Disabled: `OnSurface` at 0.38, the
selected icon `Surface`. A state layer of 40, round. Compose draws the box at 20 with a padding of 2 under a `TODO`
that the specification is not final; this package states the token's 18.

**Radio button.** An icon of 20; `OnSurfaceVariant`, `OnSurface` under the three states, `Primary` selected;
disabled `OnSurface` at 0.38; a state layer of 40. The dot is 12 and the stroke 2 in Compose's code
(`RadioButtonDotSize`, `RadioStrokeWidth`); the token file states neither.

**Switch.** A track of 52 by 32, round. Unselected: `SurfaceContainerHighest` with an outline of 2 in `Outline`, a
handle of 16 in `Outline`, `OnSurfaceVariant` under the three states. Selected: `Primary`, no outline, a handle of
24 in `OnPrimary`, `PrimaryContainer` under the three states. Pressed, either way: a handle of 28. A handle that
holds an icon is 24. Disabled: the track at 0.12, the unselected handle `OnSurface` at 0.38, the selected one
`Surface` at 1. A state layer of 40 about the handle.

**Slider.** Two tracks 16 high and a handle that is a BAR, 4 wide and 44 high, 2 wide while pressed or focused, with
6 between it and each track. Active `Primary`, inactive `SecondaryContainer`, the handle `Primary`. A stop of 4 at
the end of the inactive track, 4 from it, in `OnSecondaryContainer`. Disabled: the active track `OnSurface` at 0.38,
the inactive at 0.12, the handle at 0.38. The tracks' outer corners are full; their inner ones are 2 in Compose's
code (`TrackInsideCornerSize`, not re-read here: read in `Slider.kt` by the engineer, task 1.4).

**Chips** (assist, filter, input, suggestion; flat or elevated). 32 high, the small corner, a label in
`LabelLarge`, icons of 18, an avatar of 24. A filter chip unselected: an outline of 1 in `OutlineVariant`, label
`OnSurfaceVariant`, leading icon `Primary`. Selected: `SecondaryContainer`, no outline, label and icons
`OnSecondaryContainer`, elevation 1 under hover. An input chip the same, with its selected leading icon `Primary`.
Disabled: label and icons `OnSurface` at 0.38, a selected container and an unselected outline `OnSurface` at 0.12.

**Linear progress.** Track and active indicator 4 thick, `SecondaryContainer` and `Primary`, round; 4 between
the indicator and the REST of the track (`TrackActiveSpace`); a stop of 4 in `Primary` at the track's end. Compose's
`LinearProgressIndicator` draws the gap and the stop by default. A wavy indicator is stated too (amplitude 3,
wavelength 40), and is a second composable of Compose.

`StateLayerTokens`: hover 0.08, focus 0.1, pressed 0.1, dragged 0.16.

| The shape must say | Material 3 | Fluent 2 | Photon | Held by |
|---|---|---|---|---|
| a part's whole look | every file | every style | spec B8, B11 to B15 | `PartStyle`, one per part |
| what a condition changes of several parts | selected, error, selected and in error | checked, mixed | selected, error | a set of parts laid over (D2) |
| a kind as a recipe | four icon buttons, four chips | appearances | four and three | a table per family's kinds (D1) |
| a toggle that is off, apart from a plain button | the filled icon button | no | no | `IconButtonTheme.Unselected` (D3) |
| a part's size by condition and by state | the handle: 16, 24, 28 | no | no | `PartStyle.Width` and `Height`, `PartDiff`'s (#2569) |
| a state layer larger than its mark | 40 about 18 | no | no | the `StateLayer` part (D5) |
| a handle that narrows under a press | the slider's | no | no | `PartDiff.Width` (#2569) |
| a track that stops short of its indicator, and a stop | progress, slider | no | no | `ProgressTrack`, the `Stop` part (D7) |
| a mixed look apart from the selected one | no | yes | no | `Mixed` (D4) |
| a size of the control | icon buttons | checkbox, switch, slider, progress | icon buttons | #2570's ladder for the icon button; the others are "Gaps this found" |

## Decisions

### D1. A family's kinds are a table of the family: `IconButtonStyles`, `ChipStyles`

`VariantStyles` is a table by `Variant`. An icon button's kinds and a chip's are other sets, so each gets its table,
in the same shape: `All`, and one `PartStyle?` per kind under its name (`Standard`, `Tonal`, `Filled`, `Outline`;
`Filter`, `Input`, `Tag`), with `Of(kind)`, `LookOf`, `Merge` and `Every`. The rule that makes the nearest layer win
whole is written once, where `VariantStyles` has it today, and the three tables and #2570's `SizeStyles` call it:
`NoRepeatedCodeTests` would refuse a fourth copy.

`IconButtonKind` and `ChipKind` move to `eQuantic.UI.Primitives`, beside `Variant` and `SizeVariant`: a kind is
what a design language states a recipe for, a language's package references the vocabulary alone, and a table
answers `Of(kind)` and is held to its enum by a test only where both live. Their values do not change
(`EnumValueAbiTests`).

A kind a language has beyond the set is a named style of its package, as #2568's D5 has it:
`MaterialChips.Assist`, `MaterialChips.Suggestion`, `MaterialIconButtons.Narrow` and `.Wide`.

### D2. A condition lays a set of parts over the set at rest

#2568's D4 made a condition "a member of the slot whose type is the part's own". A control of several parts needs
that for each part, and a condition changes several at once, so the unit is the SET: a record of the component's
parts, each a `PartStyle?`, used once for the look at rest and once per condition.

```csharp
public sealed record SwitchParts
{
    public PartStyle? Track { get; init; }
    public PartStyle? Handle { get; init; }
    public PartStyle? StateLayer { get; init; }
}

public sealed record SwitchTheme
{
    public SwitchParts? Rest { get; init; }       // every switch, and one that is off
    public SwitchParts? Selected { get; init; }   // laid over while it is on
    public SwitchParts? Compact { get; init; }    // laid over on a compact target
}
```

Inside a part, hover, focus, pressed and disabled are its own diffs, so Material's `SelectedPressedHandleColor` is
`Selected.Handle.Pressed.Background` and its `DisabledSelectedTrackColor` is `Selected.Track.Disabled`. A set
merges part by part (`PartStyle.Merge`), a theme by set. No type holds itself, so the three instruments that walk a
slot by reflection reach a bottom.

**Density is one more set laid over**, as #2570's `CompactContainer` is for a size: `Compact` states what a pointer
changes (Photon: the box 20 where it is 22, the track 44 by 26, the handle 20, the dot 9) and nothing else. So
`DensityPair` has no member left and goes with `ControlMetrics.AtDensity`.

The order a component lays them in is one for every control: the set at rest, then `Compact` on a compact target,
then each condition the control is in, in the order its record declares them. A combination that is not its two
conditions laid over each other is a set of its own, laid last: a checkbox selected AND in error is filled with the
error colour, where selected fills with primary and error draws an outline.

### D3. The icon button

```csharp
public sealed record IconButtonTheme
{
    public ControlsTheme? Controls { get; init; }        // #2570: the side, the size's look, the default size
    public IconButtonStyles? Container { get; init; }    // each kind
    public IconButtonStyles? Unselected { get; init; }   // laid over a toggle that is off
    public IconButtonStyles? Selected { get; init; }     // laid over a toggle that is on
    public static IconButtonTheme Default { get; }
}
```

`IconSize`, `Radius`, `OutlineWidth`, `OutlineColor`, `GlyphColor`, `QuietFill` and `TonalPressOpacity` go: the first
two are the size's look (`Controls.Container`, `IconSize` and `Shape`), the rest each kind's recipe. The button is a
square of its ladder's height unless its size's look states a `Width`, which is how Material's narrow and wide
buttons are styles of the package. `ControlsTheme.Selected`, the selected look by SIZE that #2570 left to its first
reader, arrives here: Material's selected shape per size.

`IconButton.Build` decides nothing by its kind, its size or whether it is selected: it lays, layer by layer, the
size's look, the kind's, and where the button toggles, `Unselected` or the size's `Selected` and the kind's
`Selected`. The icon takes the container's ink and icon size, as it does today.

The ladder an icon button nests is #2570's whole record, and it reads all of it but two members: an icon button
holds one glyph, so it has no label to pad (`PaddingX`) and nothing to space (`Gap`). Their fifteen rungs are
`kept:` lines of the census with that reason, where 28 rungs are listed today. A ladder cut to what each family
reads would be a second record for one concept.

### D4. Checkbox, radio, switch and slider

`SelectionControlsTheme` keeps its place on `IAppTheme` and as each control's `style`, and holds one record per
control, so the interface does not move and a theme that forwards its slots forwards what it did:

| Record | Parts | Sets | Numbers that stay |
|---|---|---|---|
| `CheckboxTheme` | `Box`, `Mark`, `Label`, `StateLayer` | `Rest`, `Compact`, `Selected`, `Mixed`, `Error`, `SelectedError` | `Gap` |
| `RadioTheme` | `Ring`, `Dot`, `Label`, `StateLayer`, `Title` | `Rest`, `Compact`, `Selected` | `Gap`, `RowHeight`, `OptionGap` |
| `SwitchTheme` | `Track`, `Handle`, `StateLayer` | `Rest`, `Compact`, `Selected` | none |
| `SliderTheme` | `Container`, `ActiveTrack`, `InactiveTrack`, `Handle`, `Stop` | `Rest` alone, so its parts are the record's own members | `HandleGap`, `MinWidth` |

- **A part's size is its look's.** `Box.Width` and `Height`, the handle's, the track's: every `…Size`, `…Width`,
  `…Height`, `…Radius`, `…Border` and colour member of today's record becomes a member of a part.
- **`Mixed` is its own set**, laid in place of `Selected` while a checkbox is indeterminate. Material's is its
  selected look and states the same set twice; Fluent's is a stroke with no fill.
- **A switch's handle is placed by its centre**, half the track's height from the end it rests at, as Compose places
  it. `SwitchInset` goes: it was the track's height less the handle, halved, under both shipped themes, and it cannot
  hold a handle of three sizes. The handle grows about that centre under a press (#2569), and `Selected.Handle`
  restates its resting size.
- **A slider's handle and its two tracks are three boxes in a row**, as today, with `HandleGap` between them (0 in
  Photon, 6 in Material), each track's corners its own `CornerRadius`, four values. The handle states both its
  sides, so its `Pressed` and `Focus` may state a `Width`.
- **A slider's disabled group.** Photon dims a disabled slider as ONE group, at the theme's disabled opacity, and
  Material dims each part. `Container.Disabled.Opacity` states the group's; where a theme states none, the component
  reads `IAppTheme.DisabledOpacity`, which keeps falei.pt's 0.45, and a part whose `Disabled` is an empty diff is
  drawn as at rest.
- **The label** of a checkbox and of a radio's options is a part: its ink, its type, and its disabled ink, which is
  `TextMuted` today and not a dimming.

### D5. A state layer is a part that takes no room

Material's hover, focus and press on a checkbox, a radio button and a switch's handle are painted in a circle of 40
about a mark of 18, 20 or 16 to 28. It is not the mark's fill and not a shadow of it: a spread shadow around a box
with a corner of 2 is a rounded square. So each of the three controls has a `StateLayer` part, a box of the size and
shape its look states, centred on the mark and outside layout: the component places it in the mark's `Stack` at
`(mark − layer) / 2` on each axis, behind the mark. It is inside the control, so it shows the control's hover,
focus and press on both targets (#1391, #2602), and it is drawn only where a layer states something, so Photon's
controls build the tree they build today.

A negative offset in a `Stack` is drawn outside the stack's box on both targets already (`Badge.cs`:
`new Positioned(…, top: -4, end: -8)`, pinned by the variant matrix). The first task measures the one thing this
adds, that the layer does not move the row it sits in.

### D6. Chip

```csharp
public sealed record ChipTheme
{
    public float? Gap { get; init; }
    public ChipStyles? Container { get; init; }          // each kind: height, padding, shape, fill, outline, label
    public ChipStyles? CompactContainer { get; init; }
    public ChipStyles? Selected { get; init; }           // laid over a selected chip
    public ChipStyles? Icon { get; init; }               // what leads the label, as ButtonTheme.Icon
    public ChipStyles? SelectedIcon { get; init; }
    public PartStyle? Remove { get; init; }              // the input chip's remove control
    public static ChipTheme Default { get; }
}
```

`Controls` goes: a chip has one height, which is its container's (`Height`, with the compact one in
`CompactContainer`), and the 34 rungs the census lists as moving nothing go with it. `PaddingX`, the four
`Label…` members, `Radius`, `Fill`, `SelectedBorderWidth`, `OutlineWidth`, `OutlineColor`, `PressOpacity`,
`IconSize` and `RemoveIconSize` go into the looks. A tag's tint by variant needs no table: its recipe names
`ColorRole.Subtle` and `OnSubtle`, resolved for the chip's `Variant`.

### D7. Progress, refresh and skeleton

`ProgressTheme` states the bar's parts (`Track`, `Indicator`, `Stop`), the prominent bar as a set laid over
(`Prominent`), and three things that are not a box's look:

- **`TrackExtent`, a `ProgressTrack`**: `Whole`, the indicator drawn over the whole track (Photon, Fluent), or
  `Remaining`, the track drawn only past the indicator, `TrackGap` from it (Material). An anatomy a language chooses,
  a closed set by the plan's C7, where Flutter has `year2023`.
- **`Sweep` and `Shimmer`, each a `MotionSpec`**: how long the indeterminate bar's sweep and the skeleton's glint
  take, and on which curve. A slot holds a motion for the first time: one leaf form in the bridge.
- **`RefreshThreshold`**, the room the pulled content makes, with `RefreshSpinner` and `RefreshSurface` as parts.

The skeleton states `Skeleton` (the block), `SkeletonLine`, `SkeletonCircle`, and `SkeletonGlint`, a `ThemeColor`.
What stays the component's: the sweep's travel and the glint's, which follow from the segment they move, and the
direction the glint's gradient runs. Each is a `kept:` line with that reason.

`ProgressBar` names its indicator's fill by role (`ColorRole.Base` of the bar's `Variant`), so the seven lines the
census holds for its seven tints go by one recipe.

### D8. A colour between two: `ThemeColor.MidpointWith`

Photon's hover on a tinted surface is the midpoint of the fill and its pressed colour (spec §10), which
`ColorToken.MidpointWith` computes and a `ThemeColor` cannot name. `ThemeColor.MidpointWith(ThemeColor other)` joins
`WithOpacity` and `Over`: resolved leg by leg, More legs included, as `Over` is, with its form in the theme's JSON
and its twin. Without it Photon's tonal icon button and selected chip could not be recipes and keep their pins.

### D9. Every record has its `Default`, in roles

`IconButtonTheme.Default`, `ChipTheme.Default`, `SelectionControlsTheme.Default` and `ProgressTheme.Default` state
what the components draw today, as #2568's D5 has it for the button: a theme that answers no slot, which is every
consumer's, is drawn by the same recipes from its own roles. `PhotonTheme` answers each. The components'
`?? theme.BorderStrong`, `?? 2f` and `?? 0.24f` go with their switches.

### D10. Material's, from its token files

`MaterialTheme` states the tables of "What Material states", whole: the icon button's four kinds with their toggle
looks and five sizes, `DefaultSize = SizeVariant.Small`; the checkbox, the radio button, the switch with its three
handles, the slider with its bar and its stop, the filter and input chips, the linear indicator with its gap and its
stop; each state layer at 0.08, 0.1 and 0.1 of the mark's own colour, as #2568 measured Compose's ripple to take
the content's. Its slots are built per theme, in the constructor, since three roles are tokens of the scheme in
hand. The four notes that draw 18dp icons at 20 go, with #2571.

Where Compose's code and the tokens differ, the package states the tokens and its README says so: the checkbox's
18 against Compose's 20; the checkbox's ripple colour, which Compose takes from the indicator only behind
`isCheckboxStylingFixEnabled`. What the token files do not state and Compose's code does is taken from the code and
marked: the radio's dot of 12 and stroke of 2.

Material names no tag chip: the package draws `ChipKind.Tag` as its suggestion chip, flat and not pressable, which
is its choice and is said on its page, as the destructive button's is.

## Each target, and what holds it

| | The web | Photon | Email | The guard |
|---|---|---|---|---|
| Parts, sets and tables | nothing new to draw: each becomes a `BoxStyle` | the same | the same; an email draws no state | `ThemeSlotsTests` (every member crosses and merges); a test per table against its enum; `PartStyleFixtureTests` |
| A state layer | a positioned box, as `Badge`'s | the same | none | the mark's and its siblings' rectangles read with and without the layer, on both |
| The handle by its centre | the same boxes | the same | the resting handle | the handle's rectangle at each of Material's three sizes, off and on, cross-pinned |
| `MidpointWith` | resolved before lowering | resolved before the emit | the same | `ThemeColor`'s tests, against `ColorToken.MidpointWith` leg by leg |
| A motion in a slot | the loop's duration, as today | the same | none | `ThemeSlotsTests`; the census moves it |
| Photon's own | the markup it lowered to | the same commands | the same | the variant matrix, the parity fixture and the transpiled pins do not move |
| Material's | a golden per control, condition and state | the same | none | an assertion of the token's value beside each |
| No look written by a component | one tree for every target | | | the census: the family's baseline holds `kept:` lines alone; a source test per component fails on a `theme.Colors(` or a `Variant.` it reads |

Nothing here is a target's limit, so there is no ladder, and no realizer changes.

## The surface that moves

- `eQuantic.UI.Primitives`: `IconButtonStyles`, `ChipStyles`, `CheckboxParts`, `CheckboxTheme`, `RadioParts`,
  `RadioTheme`, `SwitchParts`, `SwitchTheme`, `SliderTheme`, `ProgressTrack`, `ControlsTheme.Selected`,
  `ThemeColor.MidpointWith`, the four `Default`s, and the members of D3, D4, D6 and D7 arrive. `IconButtonKind` and
  `ChipKind` arrive from `eQuantic.UI.Components`. `DensityPair` goes, and every loose member of the four records:
  `*REMOVED*` lines for 7 of `IconButtonTheme` (all but `Controls`), the 22 of `SelectionControlsTheme`, 14 of
  `ChipTheme` (all but `Gap`) and the 9 of `ProgressTheme`, each with its getter and its `init`.
- `eQuantic.UI.Components`: the two enums leave; no constructor changes.
- `eQuantic.UI.Material`: `MaterialIconButtons` and `MaterialChips` arrive.
- The developer surface outside C#: nothing.
- The migration lines an app meets, one per kind of member, with the whole table in the change's wiki entry:

  | Removed | Write instead |
  |---|---|
  | `new SelectionControlsTheme { Box = new DensityPair { Comfortable = 30 } }` | `new SelectionControlsTheme { Checkbox = new() { Rest = new() { Box = new() { Width = 30, Height = 30 } } } }` |
  | `SwitchOffTrack = c` | `Switch = new() { Rest = new() { Track = new() { Background = c } } }` |
  | `new ChipTheme { PaddingX = 20 }` | `new ChipTheme { Container = new() { All = new() { Padding = EdgeInsets.Symmetric(20, 0) } } }` |
  | `new IconButtonTheme { OutlineWidth = 2 }` | `new IconButtonTheme { Container = new() { Outline = new() { Border = new ThemeBorder(2, ColorRole.BorderStrong) } } }` |
  | `new ProgressTheme { BarHeight = 6 }` | `new ProgressTheme { Track = new() { Height = 6 } }` |
  | `eQuantic.UI.Components.IconButtonKind`, written with its namespace | `eQuantic.UI.Primitives.IconButtonKind` |

  No consumer states one of these slots (`rg "IconButtonTheme|SelectionControlsTheme|ChipTheme|ProgressTheme"` over
  the five apps finds eQuantic.Auth's forwarders alone), so each writes nothing. They name a kind ten times
  (`ChipKind.Filter` in Cura's backoffice among them), in files that import both namespaces where read.

## Gaps this found, each for another slice

| The gap | Evidence | Where it closes |
|---|---|---|
| A checkbox, a radio, a switch, a slider and a progress bar take no size | Fluent's checkbox is 16px or 20px, its slider 16px or 20px, its progress bar 2px or 4px; Fluent UI for Blazor's `CheckboxSize` and `SliderSize`; SwiftUI's `controlSize` | a slice of its own under #2452, proposed in Open 2. The sets of D2 take a size as #2570's table does, additively |
| A switch's handle holds no icon | `SwitchTokens.SelectedIconSize`, 16, and a handle of 24 when it holds one | #1045: a node the switch takes, as an icon button takes its icon |
| A slider draws no tick at a step and no value above its handle | `SliderTokens.StopIndicatorSize`, `ValueIndicatorContainerColor`; Flutter's `tickMarkShape` and `valueIndicatorShape` | #1045. A tick is the `Stop` part repeated; whether a `Positioned` can state a fraction of its stack settles how |
| A circular indicator has no track, gap or stop | `CircularProgressIndicatorTokens`; `Spinner` is a node of two members | #2451: the spinner is a paint primitive |
| A wavy indicator | `LinearProgressIndicatorTokens.ActiveWaveAmplitude` | #2533, the vector layer |
| An indicator that comes down over the content | Material's refresh, not read here beyond its place in Compose | #1045, a second member of an anatomy set |
| A dragged look | `FilterChipTokens.DraggedContainerElevation`, `StateLayerTokens.DraggedOpacity` | #2481, which adds `Dragged` to a part |
| A focus indicator in a colour of the control's own | `FocusIndicatorColor = Secondary` in four of these files | #2531 |
| A surface by level as a role | `SurfaceContainerHighest`, `SurfaceContainer` | #2450's M7; until then the theme's own token |

## Measured, and not

Read from the authors' sources: every number above. Counted in the tree: the members and the census's lines of "The
start". Computed by hand: the narrow and wide widths, and the three travels.

Not measured, each a first task: that a state layer leaves its row's layout as it was, on both targets; whether a
box inside a `Draggable` shows its `Pressed` look while it is dragged, which decides whether the slider's handle
narrows during a drag or only under a press; the theme's JSON in bytes before and after; the frame of a gallery of
these controls in `PerfHarnessTests`.

## Open

The owner's, each with the recommendation this design is written on:

1. **The estimate and the cut.** The plan gave this slice 8. It restates nine components and four slot records and
   is over 13. Recommended: three pull requests along the tasks' groups (the icon button and the chip; the checkbox,
   the radio, the switch and the slider; progress, refresh and the skeleton), each proving its part on both targets,
   the issue closing with the third. The delta's requirements divide the same way.
2. **A size for the selection controls and the progress bar.** Recommended: a slice of its own, before the tag
   since it adds a parameter to five constructors, and not inside this one.
3. **`IconButtonKind` and `ChipKind` move to the vocabulary** (D1). Recommended: yes. The alternative keeps them in
   the components and leaves each table without `Of` and without a guard beside it.
4. **Material's tag chip** is the package's choice (D10), as its destructive button is.
5. **The names**: the parts (`Box`, `Mark`, `Ring`, `Dot`, `Track`, `Handle`, `StateLayer`, `Stop`), the sets
   (`Rest`, `Compact`, `Selected`, `Mixed`, `Error`, `SelectedError`, `Unselected`, `Prominent`), `ProgressTrack`
   with `Whole` and `Remaining`, `MidpointWith`.

## Sources, each read on 2026-12-26

- Compose Material 3's token files, version 41.1.19, each under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/>:
  `IconButtonXSmallTokens.kt` to `IconButtonXLargeTokens.kt`, `IconButtonTokens.kt`, `StandardIconButtonTokens.kt`,
  `FilledIconButtonTokens.kt`, `FilledTonalIconButtonTokens.kt`, `OutlinedIconButtonTokens.kt`, `CheckboxTokens.kt`,
  `RadioButtonTokens.kt`, `SwitchTokens.kt`, `SliderTokens.kt`, `AssistChipTokens.kt`, `FilterChipTokens.kt`,
  `InputChipTokens.kt`, `SuggestionChipTokens.kt`, `LinearProgressIndicatorTokens.kt`,
  `CircularProgressIndicatorTokens.kt`, `ProgressIndicatorTokens.kt`, `LoadingIndicatorTokens.kt`,
  `StateLayerTokens.kt`, `MeasurementTokens.kt`
- Compose, `Checkbox.kt`, `RadioButton.kt`, `Switch.kt`, `IconButton.kt`, `IconButtonDefaults.kt`,
  `ProgressIndicator.kt` and `Chip.kt`, searched for the lines quoted, under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/>
- Flutter, `checkbox_theme.dart`, `switch_theme.dart`, `switch.dart`, `radio_theme.dart`, `slider_theme.dart`,
  `chip_theme.dart`, `progress_indicator_theme.dart` and `icon_button_theme.dart`, under
  <https://raw.githubusercontent.com/flutter/flutter/master/packages/flutter/lib/src/material/>
- SwiftUI, `ToggleStyle`: <https://developer.apple.com/tutorials/data/documentation/swiftui/togglestyle.json>
- .NET MAUI, `CheckBox`, `Switch`, `Slider` and `ProgressBar`, each under
  <https://learn.microsoft.com/en-us/dotnet/maui/user-interface/controls/> (`checkbox`, `switch`, `slider`,
  `progressbar`, `?view=net-maui-10.0`)
- Fluent UI React v9, the checkbox's, the switch's, the slider's and the progress bar's styles, each under
  <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/react-components/>
  (`react-checkbox/library/src/components/Checkbox/useCheckboxStyles.styles.ts`,
  `react-switch/library/src/components/Switch/useSwitchStyles.styles.ts`,
  `react-slider/library/src/components/Slider/useSliderStyles.styles.ts`,
  `react-progress/library/src/components/ProgressBar/useProgressBarStyles.styles.ts`)
- Fluent UI for Blazor, `FluentSwitch`, `FluentCheckbox` and `FluentSlider`, each under
  <https://raw.githubusercontent.com/microsoft/fluentui-blazor/dev/src/Core/Components/>

Read on 2026-12-22 for #2569's design, and relied on here: Compose's and Flutter's switch thumb, Material Web's
handle, and Fluent's switch.

What those pages did not say, so this design does not claim it: the colour of a state layer for the switch and the
radio button, which the token files read do not state; the slider's inner corner, the chips' paddings and the
duration of Compose's indeterminate sweep, which are in files searched and not read whole; any number of an Apple
toggle, slider or progress view; Carbon's and Polaris's controls of this family, which were not read; MAUI's
`ProgressBar` page, whose properties the extraction did not return, so nothing rests on it.
