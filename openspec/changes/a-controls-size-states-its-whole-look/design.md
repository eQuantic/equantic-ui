# Design

Slice 4 of `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md` (#2570), on the 1.0 path by the
owner's decision of 2026-12-21: it removes members of `ControlsTheme`, a contract record. The test of every decision
below: can Material 3's five button sizes, Apple's five control sizes, Fluent 2's three, Carbon's six and Photon's own
ladder each be written exactly as their author states them, as values and never as code, and does a component then
decide nothing by its size.

Every claim about the tree names the file or the command that shows it, read on `4dedb1413` (main with #343, #2528,
#2569, #2602 and #2482). Every claim about a design system, a framework or a platform names the page it was read
on, in "Sources", each read on 2026-12-26. No build and no test was run for this design: every number it gives about the
tree is read from the source or computed by hand from it, and is marked where it is computed.

## Prior art

**Flutter.** A button has no size. Its `ButtonStyle` holds what a size is made of, each a member of its own:
`minimumSize`, `fixedSize`, `maximumSize`, `padding`, `textStyle`, `iconSize`, `shape` and `side`, most of them a
`WidgetStateProperty`. A filled button's defaults are `minimumSize - Size(64, 40)` and `textStyle -
Theme.textTheme.labelLarge` (`filled_button.dart`). So a second size is a second `ButtonStyle` the app writes and hands
to each button, and a theme states one style per component, with no axis for size: nothing in `filled_button.dart`,
`icon_button.dart` or `button_style.dart` names an extra small or an expressive size (searched on master). What Flutter
does have is density: `VisualDensity`, "the vertical and horizontal compactness of the components", which "does not
affect text sizes, icon sizes, or padding values"; a step is 4 logical pixels (`baseSizeAdjustment`), "mobile
platforms use `VisualDensity.standard`, while desktop platforms use `VisualDensity.compact`", and a button adds the
adjustment to its minimum constraints. It got there because a Material 2 button had one size. It costs the person who
uses it every size above the first, written by hand at each call site or behind a wrapper.

**Jetpack Compose's Material 3** has no size parameter either. A button's size is the height its caller gives it, and
five functions answer "the recommended" value for a height: `ButtonDefaults.shapesFor(buttonHeight)`,
`contentPaddingFor(buttonHeight)`, `iconSizeFor`, `iconSpacingFor` and `textStyleFor`, each a `when` over the five
container heights. The token files behind them are internal. So the author's own reference makes the caller wire five
values per button, and does not wire one of them at all: `outlinedButtonBorder` reads
`ButtonSmallTokens.OutlinedOutlineWidth` at every height, where the large and extra large token files state 2dp and
3dp. Compose also has a density that is the device's and not the call site's: with
`ComposeMaterial3Flags.isPrecisionPointerComponentSizingEnabled`, "when this flag is true and a precision pointer is
present, components are resized accordingly", and the default button's minimum height is 36dp where it is 40dp, its
vertical padding 8dp where it is 10dp. The flag is false by default.

**SwiftUI.** `ControlSize` is five cases (`mini`, `small`, `regular`, `large`, `extraLarge`, the last one "resolves to
large on platforms other than visionOS"), and it is set for a hierarchy, never on a control: `controlSize(_:)` "sets
the size for controls within this view". What a size is drawn as is the system's, and Apple publishes one table of
numbers, on visionOS: "Mini (28 pt), Small (32 pt), Regular (44 pt), Large (52 pt), Extra large (64 pt)". It is the
one model read where the DEFAULT size belongs to the context, and it costs a size nobody can read or restate.

**.NET MAUI.** A `Button` defines `BorderWidth`, `CornerRadius`, `FontSize`, `Padding` and `CharacterSpacing`, each
a bindable property a `Style` sets. The page names no size and no density: a size is a style the app writes and names.

**Blazor.** The framework styles with CSS. Microsoft's Fluent UI for Blazor gives `FluentButton` a `Size`
(`ButtonSize`: `Medium`, `Small`, `Large`), handed to a web component whose stylesheet says what each is, beside
`BackgroundColor` and `Color` typed `string`. An app that wants another small writes CSS.

**What each design system states for a size** (their own sources, "Sources"):

| Author | Sizes | What a size states |
|---|---|---|
| Material 3 (Compose's token files, 41.1.19) | five, a file each | height, leading and trailing space, the space between icon and label, icon size, the label's type ROLE, the outline's width, and five shapes: round, square, pressed, selected round, selected square |
| Fluent 2 (Fluent UI React v9) | three | minimum width (64, 96, 96), padding, the type's size, line height AND weight (`fontWeightRegular` at small, `fontWeightSemibold` above), the icon (20, 20, 24); the corner is `borderRadiusMedium` at each |
| Carbon | six heights (24, 32, 40, 48, 64, 80) and an icon gap per step, as a context a component clamps to the range it supports (`layout.use('size', $min: 'xs', $default: 'lg', $max: '2xl')` for a button); density is a second context, the inline padding | height and gap; the type does not change |
| Polaris | four names over three looks (`micro`; `slim` and `medium`; `large`) | block and inline padding and a minimum height (28, 32, 36) that is one step lower from the medium breakpoint up (24, 28, 32) |
| Apple | five | not published, but the visionOS heights above |
| Photon (`docs/design/tokens.json`) | four | height, padding and label size by density; gap, icon and radius by size alone |

What they agree on, and what decides this design. **A size is a recipe**: a row of an author's table, whose members
are box numbers (a height, a padding, a gap) and looks (a type, a shape, an outline, what a press changes). **Density
is the target's** and changes numbers alone (Flutter, Compose, Carbon, Polaris, Photon). **The default size is the
language's**: Material's default button is its small one, Carbon's its `lg`, Apple's the hierarchy's. What this design
does better than each: a size is data in the theme (where Flutter and MAUI leave it to the call site, Compose to five
functions the caller wires and Blazor to a stylesheet), it holds a whole look and not a height alone (where Carbon's
and Apple's context hold one number), one call site is drawn at Google's five sizes or at Photon's by changing the
theme, and a census fails when a component decides a look by its size.

`docs/FLUTTER-PARITY.md`'s row for `ThemeData` against `CupertinoThemeData` applies (one theme, and a density read from
the target), and this change adds the row for `ButtonStyle`'s size members.

## The start, measured

- `SizeVariant` has four values (`src/eQuantic.UI.Primitives/Theme/SizeVariant.cs`), and `SizeLadder` four rungs.
- `ControlsTheme` states six ladders: `Height`, `PaddingX` and `LabelSize` by density, `Gap`, `Icon` and `Radius` by
  size. `ControlMetrics` reads each through the family's own `Controls`, the theme's, then `Sizing`.
- **Ten lookups by size end in a discard arm that answers the LARGEST rung** (`_ =>` in `Sizing.Height`, `.Avatar`,
  `.AvatarInitials`, `.PaddingX`, `.Gap`, `.LabelSize` and `.Icon`, in `ControlMetrics.Rung`, in `IconButton.Build`
  and in `Avatar.Build`), `Sizing.Radius` and `Sizing.HitTarget` test for the extra large alone, and
  `DesignSystemTsGenerator.AppendSizeSwitch` writes the extra large as `default:`. A fifth value appended to the enum
  would be drawn as the extra large by each of the ten, in silence.
- **The label's type is written three ways from one number.** `Button` takes its recipe's type at the ladder's size on
  a line box of 1.25 (`ButtonTheme.Default`: semi-bold, 0.1, a ceiling of 1.3), which its own comment says goes with
  this slice; `SegmentedControl` and `Stepper` take `theme.Type(TypeRole.Label).WithSize(…)`, the role's own line box
  and its ceiling of 2; `CodeBlock.MetricsFor` builds a monospaced style at that size. Computed by hand from
  `TypeStyle.OfSize` and `WithSize`: a medium button's label is 15 on 19 and a medium segment's 15 on 18.5.
- **The same ladder member has two fallbacks.** `Button` falls back to `theme.Shape(Medium)` (`Large` at the extra
  large), a step of the theme's scale; `SegmentedControl` and `Stepper` to `Sizing.Radius`, a literal.
- `MaterialTheme.Button` states one rung, the medium, as Material's baseline button (40dp, 24dp of padding, label
  14), and takes every other rung from `Sizing`: under Material, a large button is Photon's 48dp. Its pressed shape is
  the small step at every size.
- No consumer states a ladder: `rg "ControlsTheme|SizeLadder|DensityLadder"` over Cura, eQuantic's site, falei.pt,
  eQuantic Family and eQuantic.Auth finds one forwarder and one `new()` in a test. They name a size 61 times
  (`SizeVariant.Medium` 30, `.Large` 16, `.Small` 11, `.XLarge` 4), each of which compiles unchanged.
- The variant matrix derives its cells from `Enum.GetValues<SizeVariant>()` (`ControlMatrix.CellsOf`), so a fifth
  value is a new cell of every sized control with no edit.
- The handoff states four sizes, and the compact numbers as what a pointer changes of each row
  (`docs/design/tokens.json`, `controlMetrics.small.compact`).

## What the authors state, and whether the shape holds it

Material's five buttons, each file read whole at 41.1.19:

| | `XSmall` | `Small` | `Medium` | `Large` | `XLarge` |
|---|---|---|---|---|---|
| `ContainerHeight` | 32 | 40 | 56 | 96 | 136 |
| `LeadingSpace`, `TrailingSpace` | 12 | 16 | 24 | 48 | 64 |
| `IconLabelSpace` | 4 | 8 | 8 | 12 | 16 |
| `IconSize` | 20 | 20 | 24 | 32 | 40 |
| `LabelText` | `LabelLarge` | `LabelLarge` | `TitleMedium` | `HeadlineSmall` | `HeadlineLarge` |
| the role's size, line, weight, tracking | 14, 20, 500, 0.1 | 14, 20, 500, 0.1 | 16, 24, 500, 0.15 | 24, 32, 400, 0 | 32, 40, 400, 0 |
| `OutlinedOutlineWidth` | 1 | 1 | 1 | 2 | 3 |
| `ContainerShapeRound` | full | full | full | full | full |
| `ContainerShapeSquare` | medium, 12 | medium, 12 | large, 16 | extra large, 28 | extra large, 28 |
| `PressedContainerShape` | small, 8 | small, 8 | medium, 12 | large, 16 | large, 16 |
| `SelectedContainerShapeRound` | medium | medium | large | extra large | extra large |
| `SelectedContainerShapeSquare` | full | full | full | full | full |

The spaces are `MeasurementTokens` (`Space50` 4, `Space100` 8, `Space150` 12, `Space200` 16, `Space300` 24,
`Space600` 48, `Space800` 64). `ButtonDefaults.MinWidth` is 58dp at every size. The icon button's five files state the
same five shapes and the same outline widths per size, and its own heights, icons and three widths: they are #2572's.

| A size says | Material 3 | Fluent 2 | Carbon | Apple | Photon | Held by |
|---|---|---|---|---|---|---|
| a height, a padding, a gap | yes | padding | height, gap | height | yes | the ladder's numbers |
| those by density | behind a flag, in code | no | padding | no | height, padding | `DensityLadder` |
| the label's type whole | a role per size | size, line, weight | no | not published | a size, by density | the rung's look, `Type` |
| the icon's size | yes | yes | no | not published | yes | the rung's look, `IconSize` |
| its shape, and its pressed shape | yes | one radius | no | not published | a radius | the rung's look, `Shape`, `Pressed` |
| a selected shape | yes | no | no | not published | no | a second table of looks (D4) |
| the outline's width | yes | no | no | not published | no | `OutlineWidth` (D5) |
| a square form beside the round one | yes | `shape` | no | not published | no | a named style of the package |
| which size is the default | small | medium | `lg` for a button | the hierarchy's | medium; large for a field | `DefaultSize` (D6) |
| a minimum width by size | no, 58 | yes | no | not published | no | not yet: "Gaps this found" |

## Decisions

### D1. `SizeVariant.XSmall`, appended, and no lookup falls through

`XSmall = 4`, after `XLarge = 3`: the enum is append-only (`EnumValueAbiTests`), so its order is its ABI and not its
scale. Nothing in `src` or `samples` compares two sizes by `<` or `>` today (`rg`, 2026-12-26), and nothing may: a
size is a name of a rung.

Every lookup by size names every value and refuses one outside the enum, as `VariantStyles.Of` does: the ten
discard arms of "The start" go. `SizeLadder` gains `XSmall` and answers a size itself, `SizeLadder.Of(SizeVariant)`,
and `DensityLadder.Of(SizeVariant, Density)`, so `ControlMetrics.Rung`'s private switch goes and one place knows the
record's members. `Sizing`'s switches name five arms and throw on a sixth, and the generator writes a `case` per
value and a `default` that throws, the twin of the same refusal.

Two guards hold it, because a discard arm is silent, and each holds its own half. `SizeLookupRefusalTests` holds
every LOOKUP: it calls every function of `Sizing` that takes a size, the `Of` of both ladders and `SizeStyles.Of` with
a value outside the enum and expects the refusal, so a discard arm put back in any of them fails naming it. The variant
matrix holds what is DRAWN: no sized control's extra small cell equals another size's cell of the same variant and
density, so a component that draws the extra small as another size fails naming itself. The matrix cannot hold a lookup
by itself, since a cell differs by any one of the values it draws: with `SizeLadder.Of`'s arm discarding to the extra
large, `Avatar` and `IconButton` fail and the controls that read other values beside it do not. A control every size of
which draws alike (a culture switcher with one culture) is left out of the comparison, having nothing to fall through to.

### D2. A size's look is a part look: `SizeStyles`

A `sealed record` in the shape `VariantStyles` has: one `PartStyle?` per value of `SizeVariant`, under its name, and
`All`, laid under each. `Of(size)` is `PartStyle.Merge(All, <its member>)`; `Merge` lays one table over another with
the nearest layer winning whole, as `VariantStyles.Merge` does; `LookOf(under, over, size)` reads one size through two
tables without merging the other four. A test holds the record to the enum: a size appended later fails until it has
its member.

```csharp
Container = new SizeStyles
{
    All = new PartStyle { Shape = ShapeScale.Full, Transition = morph },
    Small = new PartStyle { Type = type.LabelLarge, IconSize = 20, Pressed = new PartDiff { Shape = ShapeScale.Small } },
    Large = new PartStyle { Type = type.HeadlineSmall, IconSize = 32, Pressed = new PartDiff { Shape = ShapeScale.Large } },
}
```

This is where a rung keeps its **type**, its **icon**, its **shape at rest** and its **pressed shape**: they are
members a part look already has (`Type` and `Role`, `IconSize`, `Shape` and `CornerRadius`, `Pressed.Shape` since
#2569), so a size states them in the one type every part of every family states its look in, and a member a later
slice adds to `PartStyle` is a member a size can vary with no change here. The type is a whole `TypeStyle`, so it
carries its own `Scaling` and #343's curve reaches it: Material's rungs grow by `TypeScaling.Platform`, Photon's by the
handoff's growth and ceiling.

The plan's C5 has the rung gain "the label's type as a style, the outline's width and the shapes" as members of the
ladder. Written that way the shapes are three more ladders of a new type, and they cannot be composed with a kind:
`PartStyle.ApplyTo` REPLACES a box's own state diff with the look's (`Applied`), so a pressed corner the component
wrote from a ladder would be lost under any kind that states a pressed fill. As a part look, the size's pressed shape
and the kind's pressed fill merge member by member, which is what `MaterialTheme` already relies on inside one table.
This is the one place this design departs from the plan's shape, and it is the answer to where the shapes belong now
that `PartDiff` has `CornerRadius`, `Width` and `Height`.

### D3. The ladder holds the looks: `ControlsTheme.Container` and `.CompactContainer`

```csharp
public sealed record ControlsTheme
{
    public SizeVariant? DefaultSize { get; init; }       // D6
    public DensityLadder? Height { get; init; }
    public DensityLadder? PaddingX { get; init; }
    public SizeLadder? Gap { get; init; }
    public SizeLadder? OutlineWidth { get; init; }       // D5
    public SizeStyles? Container { get; init; }          // the look of the control's container at each size
    public SizeStyles? CompactContainer { get; init; }   // what a compact target lays over it
}
```

`LabelSize`, `Icon` and `Radius` go: a size's type, icon and corners are its look's `Type`, `IconSize` and `Shape` or
`CornerRadius`, and two ways to state one corner is the shape this slice exists to end. The issue names `LabelSize`
alone; the other two are the same fold, and no consumer states either.

**What stays a number, and what stays by density.** `Height` and `PaddingX` are numbers by size and density, as today:
twenty call sites compute with a height (a tree's row, a menu's item, a stepper's square arms), and a part look's
`Height` is a `SizeValue` that may fill or hug. `Gap` is a row's and no member of a box. Density is the target's and
changes how big a thing is, never what it is drawn with: in every author read it moves a height or a padding, and in
Photon's handoff the label's size as well. So the looks have ONE table, and a second that a compact target lays over
it, stating only what a pointer changes, which is the handoff's own shape (`controlMetrics.small.compact` holds three
numbers). Photon's `CompactContainer` states a `Type` per size and nothing else; Material's states nothing. A side of
looks per density, as `DensityLadder` has for numbers, would make every theme say each look twice.

`ControlsTheme` is the home, and not each family's slot, for the reason the ladder exists: a control of a given size
measures the same in every family (`Sizing`'s own summary), every family's slot already nests a `Controls`, and the
theme's shared `Controls` then states once what its families share, each family stating what differs.

### D4. A condition by size is a second table, and arrives with its first reader

Material states a selected shape per size (`SelectedContainerShapeRound`), for a toggle. By #2568's D4 a condition is a
look laid over, so a selected look by size is a second `SizeStyles` beside `Container`. No component of this slice
reads one: `Button` has no selected condition (a toggle button is #2454's, by the plan), and `IconButton`, which has
one, is restated in #2572. So `ControlsTheme.Selected` arrives in #2572 with the icon button as its reader, and the
census never lists a member nothing reads. The values are in the table above for both slices.

### D5. The outline's width at a size: `ControlsTheme.OutlineWidth`

After #712 a border is one value, and a look laid over another replaces it whole. Material states the outline's
COLOUR by kind (`OutlinedButtonTokens.OutlineColor`) and its WIDTH by size (`ButtonLargeTokens.OutlinedOutlineWidth`),
so neither table can hold the outline alone: laid under the kind, the size's border is replaced; laid over it, it gives
a filled button an outline. The width is therefore a number of the ladder, `OutlineWidth`, a `SizeLadder`: where the
ladder states one for the size, the outline the kind states is drawn at it, at rest and in each state and condition
that states a border.

- `ThemeBorder.WithWidth(float width)`: the same border with every side that has a width at this one, beside #712's
  `Border.WithColor`.
- `PartStyle.WithOutlineWidth(float width)`: the look with its `Border`, and the `Border` of its `Hover`, `Focus`,
  `Pressed` and `Disabled`, each taken through `WithWidth`. A look with no border is itself.

A rung left null keeps the width the kind states, which is every rung of `PhotonTheme`, so no pin moves. This is the
one member where the ladder is read after the look: a width has no colour to be drawn in before the kind is known.

### D6. The size a control takes when none is stated is the theme's: `ControlsTheme.DefaultSize`

Material's default button is its SMALL one: Compose's `Button` is `ButtonDefaults.MinHeight`, which is
`ButtonSmallTokens.ContainerHeight`, 40dp, and its medium is 56dp. Carbon's button defaults to `lg`. Here the default
is the constructor's (`SizeVariant size = SizeVariant.Medium`), so naming Material's sizes by their names would draw
every `Button("Save")` of an app at 56dp where Compose draws 40, and keeping the default at 40 would misname the other
four. The default is a value of the language.

The `size` parameter and the `Size` property of the controls whose family nests a ladder become `SizeVariant?`:
`Button`, `IconButton`, `TextInput`, `NumberInput`, `MoneyInput`, `FormInput`, `FormSubmit`, `Stepper` and
`SegmentedControl`. Null is "the theme's": the family's `Controls.DefaultSize` in the instance's style, then the
theme's family slot, then the theme's `Controls`, then the component's own (medium, and large for a field, as today).
A call site that names a size compiles as it is. `Avatar` and the three code surfaces keep their own default until
their slices give them a slot to read one from.

### D7. One order, the nearest layer whole

A sized control resolves through five layers, the nearest first: its own `style`; the theme's family slot; the theme's
`Controls`; the SDK's default for the family (`ButtonTheme.Default`); `Sizing`.

- **A number** (height, padding, gap, outline width, default size) is the first rung that answers, at the context's
  density. This is today's order with the family's `Default` added beneath the theme, where `Button` laid it above.
- **The container's look** is each layer's laid over the one beneath: within a layer the size's look
  (`Controls.Container`, then `CompactContainer` on a compact target), then the kind's (`Container.Of(variant)`). So a
  kind's member beats a size's of the same layer, as a family's look beat the ladder's number, and a nearer layer beats
  both of a farther one, as `VariantStyles.Merge` already says of kinds.

`Button.Build` then writes the box's anatomy (the ladder's height and padding, the minimum width, whether it fills,
one line) and lays that one look over it. The rule that resized a recipe's type to the ladder's size, with its line box
of 1.25, goes: a rung states its type whole, and a kind's look that states a `Type` or a `Role` states the label's
type at every size, as any nearer look does. `ButtonLabelTypeTests` is rewritten to that.

`SegmentedControl`, `Stepper` and `CodeBlock` are other slices' families (#814, #2573, #2576). Here each reads the
rung's look where it read the three numbers: the look's `Type` (the code block its size), and its corners, keeping
the fallback it has today where the look states none, so they draw what they drew.

`PhotonTheme` answers `ButtonTheme.Default` as its `Button` slot, so its button's own label sits at the slot's place,
ahead of the theme's shared ladder, and a theme that answers no `Button` slot has it beneath its own `Controls`.

The merges allocate, and `PerfHarnessTests` holds the frame after a press under 31,744 bytes: a null layer is
skipped, and a record that is also a nearer layer is laid once, at the nearer place, as `VariantStyles.LookOf` already
skips the default beneath a slot that is the default. The first task of the tasks measures the frame before anything
else is decided.

### D8. Photon states today's values, and an extra small of its own

- `Sizing` gains its arms for the extra small, and `docs/design/tokens.json` its row (`controlMetrics.xsmall`,
  `avatar.xsmall`, `sizeVariants.values[4]`), held by `HandoffTokenPinTests`: height 24, padding 8, gap 4, label 12,
  icon 16, radius 6, hit 48; compact height 20, padding 6, label 11, hit 24; avatar 20 with initials at 9. These are
  the owner's to set (Open, 1): they continue the ladder's 8dp step downwards to the height Carbon's `xs` and Fluent's
  small icon button stand at, keep a pointer's target at `Touch.MinPointerTarget`, and take the scale's small step as
  the corner, since 10 on a box 24 high is nearly a pill.
- `PhotonTheme.Controls` states the numbers from `Sizing` as today, and its `Container` the look every sized control
  shares: the icon and the corner per size, and the label as the theme's `Label` role at the rung's size, which is what
  a segment and a stepper draw, with the compact sizes in `CompactContainer`.
- `ButtonTheme.Default.Controls` states the button's own: its label per size (semi-bold, 0.1, on 1.25, a ceiling of
  1.3) with its compact side, the icon per size, and `Shape = ShapeScale.Medium` (`Large` at the extra large), a step
  of the theme in hand, so a theme that answers no slot keeps its own corners as today. `Container.All` loses its
  `Role` and `Type`, which were the same fact.

Every pinned cell of the variant matrix, the parity fixture and the transpiled pins stays byte for byte. The matrix
gains the extra small's cells and one cell per sized control with no size stated.

### D9. Material's five sizes, from the token files

`MaterialTheme.Button.Controls` states the table above whole, at both densities: `Height`, `PaddingX`, `Gap`,
`OutlineWidth`, and `Container` with each size's `Type`, `IconSize` and pressed `Shape` over `All`'s `Shape =
ShapeScale.Full`; and `DefaultSize = SizeVariant.Small`. The package states the token files' values where Compose's
code departs: the 2dp and 3dp outlines, which `outlinedButtonBorder` does not draw, and no 36dp button under a pointer,
which is a flag of Compose's code that is off by default.

- **`MaterialTypeScale`**, a record of the package published in `Values` beside `MaterialColorRoles`: Material's
  fifteen roles under Material's names, from `TypeScaleTokens` (display 57/64, 45/52, 36/44; headline 32/40, 28/36,
  24/32; title 22/28, 16/24, 14/20; body 16/24, 14/20, 12/16; label 14/20, 12/16, 11/16, with their weights and
  trackings), each on `TypeScaling.Platform`. Three of the five rungs name a role the vocabulary's ten do not have, and
  `MaterialTheme.Type` reads the same record, so no number of the scale is written twice.
- **`MaterialButtons.Square`**, a style a button is handed, as `Elevated` is: `ContainerShapeSquare` per size.
- `MaterialButtons.Text` loses its 12dp of padding and `Elevated` its 24: the padding is the size's, as it is in
  Compose's overloads that take `shapes` (`contentPaddingFor(ButtonDefaults.MinHeight)` for all five kinds). The
  pressed shape leaves `Container.All` for the sizes.
- `OneSize`, the helper `MaterialTheme` writes a one-height family with, states the fifth rung, and a test holds that
  every `SizeLadder` a shipped language states is whole, so a rung left out cannot take Photon's number in silence.

Three things change for an app on `MaterialTheme`, each towards Google's own: a button that names no size keeps its
40dp and is padded by 16 where it was 24; a text button is padded by 16 where it was 12; and a button that names
`Medium`, `Large` or `XLarge` is 56, 96 or 136 high with its role's type, where it took Photon's 40, 48 and 56.

## Each target, and what holds it

| | The web | Photon | Email | The guard |
|---|---|---|---|---|
| A fifth size | nothing new to draw | the same | the same | the refusal test and the fall-through assertion of D1; `EnumValueAbiTests`; the matrix's new cells |
| A size's look | a part look becomes a `BoxStyle`, lowered as today | the same `BoxStyle` | the same; an email draws no state | `SizeStylesTests` (the record against the enum, `Merge`, `LookOf`); `ThemeSlotsTests` (every member crosses and merges); the census |
| The outline at a size | #712's border | #712's border | #712's | a golden of the outlined button at each size with its width asserted |
| The label's type | #343's expressions | #343's resolution | the style's size | the label's size, line box and weight asserted beside each golden |
| The pressed shape at a size | #2569's corner in the state's rule | #2569's corner | none | the pressed corner asserted at each size, 8, 8, 12, 16, 16 |
| Photon's own | the markup it lowered to | the same commands | the same | the variant matrix, the parity fixture and the transpiled pins do not move |

Nothing here is a target's limit, so there is no ladder. No realizer changes: the slice is vocabulary, theme and
components.

## The surface that moves

- `eQuantic.UI.Primitives`: `SizeVariant.XSmall`, `SizeLadder.XSmall` and `.Of`, `DensityLadder.Of`, `SizeStyles`,
  `ControlsTheme.Container`, `.CompactContainer`, `.OutlineWidth` and `.DefaultSize`, `ThemeBorder.WithWidth` and
  `PartStyle.WithOutlineWidth` arrive. `*REMOVED*`, each with its getter and its `init`: `ControlsTheme.LabelSize`,
  `.Icon`, `.Radius`.
- `eQuantic.UI.Components`: the `size` parameter and the `Size` property of the nine controls of D6 become
  `SizeVariant?`, and their factories with them.
- `eQuantic.UI.Material`: `MaterialTypeScale` and `MaterialButtons.Square` arrive.
- The developer surface outside C#: nothing.
- The migration lines:

  | Removed | Write instead |
  |---|---|
  | `LabelSize = new DensityLadder { Comfortable = new SizeLadder { Medium = 14 } }` | `Container = new SizeStyles { Medium = new PartStyle { Type = TypeStyle.OfSize(14, weight, tracking, scaling) } }`, and the compact side in `CompactContainer` |
  | `Icon = new SizeLadder { Medium = 20 }` | `Container = new SizeStyles { Medium = new PartStyle { IconSize = 20 } }` |
  | `Radius = new SizeLadder { Medium = 8 }` | `Container = new SizeStyles { Medium = new PartStyle { CornerRadius = new CornerRadii(8) } }`, or `Shape`, a step of the theme's scale |
  | a `switch` over `SizeVariant` with no arm for `XSmall` | the arm; one that ended in a discard now answers the extra small as its largest |

  An app that states no ladder writes nothing, which is every consumer measured.

## Gaps this found, each for another slice

| The gap | Evidence | Where it closes |
|---|---|---|
| A minimum width by size | Fluent's button: `minWidth` 64px at small, 96px at medium and large; `ButtonTheme.MinWidth` is one number | Fluent's slice of #2454: `PartStyle.MinWidth`, mirrored from `BoxStyle`, which a size's look then states. Additive |
| Whether a field has a small size is written in the component | `TextInput`, `NumberInput` and `MoneyInput` throw on `Small` for Photon's spec B9; they refuse the extra small the same way here | #815, with the field's slot |
| A sized control's default look outside the button is still code | `SegmentedControl` and `Stepper` resize the theme's `Label` role; `CodeBlock` builds a style at the rung's size | #814, #2573, #2576 |
| The size is the call site's or the theme's, never a subtree's | SwiftUI's `controlSize(_:)`, Carbon's layout context | `theme.With(controls: new ControlsTheme { DefaultSize = … })` on a `Theme` node states it for a subtree today; whether that is enough is #2454's Apple slice to say |

## Measured, and not

Read from the authors' sources on 2026-12-26: every number of the tables above.

Computed by hand from the tree's formulas, not run: the two line boxes of "The start", and that
`PhotonTheme.Type(TypeRole.Label).WithSize(15)` is 15 on 18.5 (`round(16 × 15 / 13 × 2) / 2`).

Measured before any edit, on the branch with #712 merged (2026-12-26, an Apple silicon Mac), by a temporary test in
`PerfHarnessTests` that was not committed: the frame after a press over `StatefulDashboard` (the scene of
`AFrameAfterAPress_StaysUnderItsCeiling`, ceiling 31,744 bytes) and the UTF-8 bytes of `ThemeBridge.SerializeJson`,
with a record writer that writes `{}` for each of Material's records.

| Before | `PhotonTheme` | `MaterialTheme` |
|---|---|---|
| the frame after a press | 30,552 bytes | 31,872 bytes |
| the theme's JSON | 11,716 bytes | 14,265 bytes |
| its `controls` member | 567 bytes | none |
| its `button` member | 9 bytes (`null`, the SDK's default) | 5,324 bytes |

Measured again the same way after groups 2 to 7, on the same Mac:

| | `PhotonTheme` | `MaterialTheme` |
|---|---|---|
| the frame after a press | 30,952 bytes | 33,280 bytes |
| the theme's JSON | 12,234 bytes | 14,942 bytes |
| its `controls` member | 1,038 bytes | none |
| its `button` member | 9 bytes | 5,977 bytes |

The frame is within the ceiling; a first build of the button allocated 31,752, eight bytes over, by starting each look
from an empty `PartStyle`. The JSON's growth is the size looks of `controls` (their types per size and density, icons
and shape steps), the extra small's rungs, and the extra small on `IconButton`'s and `Badge`'s ladders; Material's is
its per-size button table. Not compared: a Compose screenshot of the five sizes, which this repository's CI cannot
take; the goldens assert the tokens' values.

## Open

The owner's, each with the recommendation this design is written on. The implementation takes each with its
recommendation, as the delivery's brief states; the pull request is where the owner confirms or changes one:

1. **Photon's extra small.** The handoff has four sizes, and the fifth is a design decision of Photon's own system.
   Recommended: the row of D8. The alternative that keeps more room for a finger, 28 and 24 high, breaks the ladder's
   8dp step.
2. **A control's default size is the theme's** (D6), which makes nine `size` parameters nullable. Recommended: yes.
   Without it Material's five sizes cannot be named by their names and keep Compose's default at 40dp. Its tasks are a
   group of their own, so it can be held back; Material's default button is then its medium, 56dp, until it lands.
3. **`Icon` and `Radius` leave the ladder with `LabelSize`** (D3). Recommended: yes, before the tag. Kept, a corner
   has two homes for good.
4. **Photon's label has two line boxes and two ceilings**, the button's and the segmented control's. The handoff
   states a size per rung and neither. Recommended: keep both as data in this slice, so no pin moves, and settle which
   is Photon's with #814.
5. **The estimate.** The issue carries 5. With the fold of D3 and the default of D6 this is 13 on the board.
6. **The names**: `SizeStyles`, `Container`, `CompactContainer`, `OutlineWidth`, `DefaultSize`, `MaterialTypeScale`.

## Sources, each read on 2026-12-26

- Compose Material 3's token files, version 41.1.19, each under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/>:
  `ButtonXSmallTokens.kt`, `ButtonSmallTokens.kt`, `ButtonMediumTokens.kt`, `ButtonLargeTokens.kt`,
  `ButtonXLargeTokens.kt`, `BaselineButtonTokens.kt`, `OutlinedButtonTokens.kt`, `FilledButtonTokens.kt`,
  `MeasurementTokens.kt`, `ShapeTokens.kt`, `TypeScaleTokens.kt`, `TypefaceTokens.kt`, the five
  `IconButton…Tokens.kt` of the sizes; and the directory's listing, 132 files, through GitHub's API
- Compose, `Button.kt`, `PrecisionPointer.kt` and `ComposeMaterial3Flags.kt`, under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/>
- Flutter, `button_style.dart`, `button_style_button.dart`, `theme_data.dart`, `filled_button.dart` and
  `icon_button.dart`, under <https://raw.githubusercontent.com/flutter/flutter/master/packages/flutter/lib/src/material/>
- SwiftUI, `ControlSize` and `controlSize(_:)`, from each page's data:
  <https://developer.apple.com/tutorials/data/documentation/swiftui/controlsize.json>,
  <https://developer.apple.com/tutorials/data/documentation/swiftui/view/controlsize(_:).json>
- Apple, Human Interface Guidelines, buttons:
  <https://developer.apple.com/tutorials/data/design/human-interface-guidelines/buttons.json>
- Fluent UI React v9, the button's styles:
  <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/react-components/react-button/library/src/components/Button/useButtonStyles.styles.ts>
- Carbon, the layout tokens and the button:
  <https://raw.githubusercontent.com/carbon-design-system/carbon/main/packages/styles/scss/utilities/_layout.scss>,
  <https://raw.githubusercontent.com/carbon-design-system/carbon/main/packages/styles/scss/components/button/_button.scss>
- Polaris, the button's styles and the size tokens:
  <https://raw.githubusercontent.com/Shopify/polaris/main/polaris-react/src/components/Button/Button.module.css>,
  <https://raw.githubusercontent.com/Shopify/polaris/main/polaris-tokens/src/size.ts>
- .NET MAUI, `Button`: <https://learn.microsoft.com/en-us/dotnet/maui/user-interface/controls/button?view=net-maui-10.0>
- Fluent UI for Blazor, `FluentButton` and `ButtonSize`:
  <https://raw.githubusercontent.com/microsoft/fluentui-blazor/dev/src/Core/Components/Button/FluentButton.razor.cs>,
  <https://raw.githubusercontent.com/microsoft/fluentui-blazor/dev/src/Core/Enums/ButtonSize.cs>

What those pages did not say, so this design does not claim it: any number for an Apple control outside visionOS; the
values behind Fluent's tokens (`fontSizeBase200`, `spacingHorizontalS`), which its themes hold; Carbon's type per
size beyond the button's stylesheet naming one style; what Compose's samples pass for an extra small button. Not
reached: <https://m3.material.io> (not tried again, as the plan found it answers a title alone), and
<https://www.fluentui-blazor.net/Button>, which answered an empty page, so its source was read in its place.
