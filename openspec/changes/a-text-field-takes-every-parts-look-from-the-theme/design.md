# Design: a text field's every part takes its look from the theme, and its label sits where its language puts it

Issue #815, slice 7 of #2452's plan. Written on 2026-12-26 against the branch
`feat/a-text-field-takes-every-parts-look-from-the-theme` at `582ad3786` (main plus #343, #2528, #2569, #2602,
#2482 and #712, with #2570's design in the tree). Nothing was built and no suite was run: every claim about the tree
names its file, every claim about another system names its page in "Sources", each read on 2026-12-26, and what
nobody read or measured is marked so.

## Prior art

### Flutter (read: `input_decorator.dart`, `input_border.dart`)

`InputDecoration` is data (label, hint, helper, error, prefix, suffix, icons, counter, borders per state) and
`InputDecorator` is the widget that draws it around ANY child: a text field, and a dropdown's closed field, use the
same one. `floatingLabelBehavior` is `never`, `auto` or `always`, and `floatingLabelAlignment` moves the raised label.
The label floats by a TRANSFORM: one controller of 167 ms on `Curves.fastOutSlowIn` scales it to `_kFinalLabelScale =
0.75` and translates it, and the hint fades in 20 ms. An outline's gap is the border's own job:
`OutlineInputBorder.gapPadding = 4.0`, and `paint(gapStart, gapExtent, gapPercentage)` leaves
`(gapPadding + gapExtent + gapPadding) * gapPercentage` undrawn, with `gapExtent = label.width * 0.75`.

Why it got there: one decorator for every control was right, and is taken here (`Field`). What it costs: the raised
label is the resting one scaled, so its line box is 24 x 0.75 = 18 and its tracking 0.5 x 0.75 = 0.375, where
Material's `BodySmall` is 16 and 0.4 (a ratio in Flutter multiplies the font size, so neither number is carried over
from it); the decorator is handed `isFocused`, `isHovering` and `isEmpty` and rebuilds on each; and a border per state
is five members (`enabledBorder`, `focusedBorder`, `errorBorder`, `focusedErrorBorder`, `disabledBorder`) beside state
properties elsewhere.

### Jetpack Compose (read: `TextFieldDefaults.kt`, `internal/TextFieldImpl.kt`, `OutlinedTextField.kt`, the tokens)

The author's reference. `TextFieldLabelPosition` is `Above(alignment)`, `Inside(isAlwaysMinimized,
minimizedAlignment, expandedAlignment)` or `Cutout(…)` (`Attached` is deprecated). The field is in one of three
phases, `Focused`, `UnfocusedEmpty` or `UnfocusedNotEmpty`, and four values follow the phase:

- the label's progress, 1 unless the field is unfocused, empty and the label may expand, on
  `MotionSchemeKeyTokens.FastSpatial` (a spring of damping 0.9 and stiffness 1400; 0.6 and 800 in the expressive
  scheme). The label's type is `lerp(bodyLarge, bodySmall, progress)`: the text is set again at each frame, in a real
  style;
- the placeholder's opacity, 1 while focused, 0 otherwise when the label may expand; it fades in on `SlowEffects`
  (1.0 and 800) and out on `FastEffects` (1.0 and 3800);
- the prefix's and the suffix's opacity, 1 unless unfocused and empty, on `FastEffects`;
- the label's colour, on `FastEffects`.

The label is placed by layout at `lerp(startY, endY, progress)`: for a single line, from the container's vertical
centre to the top padding (inside) or to minus half its own height (cut out); for several lines, from the top padding
plus half a `BodySmall` line. Cut out, it also travels from after the leading icon to the start padding. The outline
is drawn whole and then clipped by `clipRect(…, ClipOp.Difference)`: the label's measured width times the progress,
with `OutlinedTextFieldInnerPadding = 4.dp` to each side, across the top edge. Numbers: `MinHeight = 56.dp`,
`MinWidth = 280.dp`, `TextFieldPadding = 16.dp`, `TextFieldWithLabelVerticalPadding = 8.dp`, `SupportingTopPadding =
4.dp`, `PrefixSuffixTextPadding = 2.dp`, `AboveLabelHorizontalPadding = 4.dp`, `AboveLabelBottomPadding = 4.dp`.

What it costs: a recomposition per phase, a custom layout per placement (`InsideTextFieldLayout`,
`CutoutTextFieldLayout`), and looks that are functions of booleans (`labelColor(enabled, isError, isFocused)`), which
nothing can read, merge or check. Its hover tokens are never drawn: `TextFieldColors` has no hovered colour.

### Material Web (read: `field/internal/_outlined-field.scss`, `field/internal/field.ts`, the token files)

The outline is three pieces, `.outline-start`, `.outline-notch` (which holds the floating label and so is as wide as
it) and `.outline-end`, and the notch's top line is two panels that scale to nothing while `.populated` or `.focused`.
The label is animated in script, 150 ms on the standard easing, from a transform that makes the floating label cover
the resting one. `populated` is a class the element sets from its value. Its tokens add what Compose's file lacks:
`label-text-populated-size` and `-line-height` (`BodySmall`'s), `top-space` and `bottom-space` 16px,
`with-label-top-space` and `-bottom-space` 8px, `leading-space` and `trailing-space` 16px, the affix spaces 2px.

### Blazor and .NET MAUI

MAUI's `Entry` (read: `Entry.cs`, `InputView.cs`) has a text, a placeholder and its colour, a clear button's
visibility and `IsReadOnly`: no label, no supporting line, no error. A label is another view the page lays out, so a
language's field is a control of that language's package. Blazor styles with CSS; Fluent UI Blazor's text field was
not read (its source path answered 404).

### The other design systems, for which parts a field has

| System | Label | Parts beyond the entry | What a state changes | Read in |
|---|---|---|---|---|
| Fluent 2 | above, or beside in 33% of the row (`orientation`) | content before and after, a validation message with an icon, a hint | the wrapper's border by hover and press, its bottom side a stronger colour; a 2px brand line under the field that grows on `:focus-within`, entering on `durationNormal` and leaving on `durationUltraFast`; invalid recolours the border; three sizes | `useInputStyles.styles.ts`, `useFieldStyles.styles.ts` |
| Carbon | above; inside in the fluid form | helper text, an invalid and a warning icon inside the field, a counter, a read-only look | invalid and warning outlines, read-only is transparent | `_text-input.scss` |
| Polaris | above, hidden by `labelHidden`, with an action beside it | prefix, suffix, a clear button, a character count, help text, a connected control to a side | focus, error, read-only, disabled; a borderless and a slim variant | `TextField.module.css`, `Labelled.tsx` |
| Apple | no label of the field's own: "it can also be useful to include a separate label describing the field"; a placeholder as the hint | a Clear button at the trailing end | not published; SwiftUI lists `automatic`, `plain` and `roundedBorder` styles | `text-fields.json`, `textfieldstyle.json` |

### What this design takes, and does better

One decorator around any control (Flutter). The three placements and the three phases (Compose). Data a theme states
and an instance lays over, part by part and state by state, where Compose has functions and Flutter a member per
state (#2452's rule). And no rebuild: every phase is a state the realizer tells, so the server's first paint is the
field as it is, which neither Flutter's web, nor Material Web (a class set in script), nor Compose can say.

## The start, measured

- `TextInput` (`src/eQuantic.UI.Components/TextInput.cs`) is a `StatefulComponent` that keeps `_focused` and calls
  `SetState` on each focus. It draws a column: a `LabelPart` around the title, the container, a `DescriptionPart`
  around a `LiveRegion` around the helper or the error. It writes `theme.TextSecondary`, `theme.TextMuted`,
  `theme.Colors(Variant.Primary).Base`, `theme.Colors(Variant.Destructive).Base`, `TypeRole.BodyL` and a fixed
  `Height`.
- `NumberInput`, `MoneyInput`, `FormInput` and `DatePicker` each build a `TextInput`. `SearchField`, `Select` and
  `TimePicker` each write their own container.
- **`TextArea`, `PasswordInput` and `MaskedInput` are not components of this tree** (no file, no factory in
  `UI.cs`). A password is `TextInput(obscure: true)`, a mask is `TextInput(formatter: …)`, and several lines are
  `TextEntry(lines: …)`, which `TextInput` does not hand through.
- `InputTheme` has 22 members, one colour or one number each, and no state.
- A `Control` (#2602) carries hover, focus and press to every box inside it, by rules alone on the web
  (`StyleAtomizer.FocusedNode`: `.eq-control:has(:focus-visible):not(…)`). No state says "holds text".
- `StyleDiff` has ten members: no type. A state cannot change a text's size.
- `StyleDiff.Transform` exists, with `Transform2D.FractionalTranslate`, a fraction of the box's own size
  (`openspec/specs/interaction-states`, "A translation can be a fraction of the box's own size"). A label's travel can
  be said with it.
- `Border` (#712) has four sides, `Align` and `Overlay`; a state's border is the whole border and takes no room. It
  cannot leave part of a side undrawn.
- A type grows per role on the web through `var(--eq-rem)` (`TypeCss.cs`), so a component cannot compute a distance
  from a line height at build: a travel that depends on a line must be said as a fraction of a box.
- The census's 87 lines for this slice are in the proposal. `Select`'s 21 include its panel's rows
  (`Colors(Primary).Subtle`, `Anchored.Gap`), which the plan gives to #2573, and `Stepper`'s 13 are tagged `#815`
  although `Stepper` reads `SegmentedTheme` and issue #814 names it.

## Decisions

### D1. The parts, and the one component that draws them: `Field`

A field has eleven parts, the union of the systems read:

| Part | What it is | Drawn as |
|---|---|---|
| `Container` | the surface the entry sits in | a box: fill, border, shape, padding, elevation |
| `Indicator` | a line the field shows its state on (Material's active indicator, Fluent's focus line) | a box laid over the container's whole rectangle, drawing no fill: its border's bottom side and its transform are the look |
| `Label` | the field's title | a box around the developer's node |
| `Input` | the entry's own text and caret | the box around the control |
| `Placeholder` | the hint shown while the entry is empty | a box over the entry |
| `Prefix`, `Suffix` | text before and after the value | a box each |
| `Leading`, `Trailing` | content at each end of the row | a box each, handing down an icon size and an ink |
| `Supporting` | the helper or the error line | a box under the container |
| `Counter` | a count at the end of the supporting line | a box |

`Field` is a public component of the catalog, composed of the vocabulary every app has:

```csharp
Field(child: TextEntry(value, onChanged), title: "Email", helper: "We never share it", leading: Icon(Icons.Mail))
Field(child: tagEditor, title: "Tags", populated: tags.Count > 0)          // an app's own control
```

Its parameters are nodes named as Flutter names them (`title`, `helper`, `error`, `leading`, `trailing`, `prefix`,
`suffix`, `placeholder`, `counter`, `child`), with `populated` (D3), `disabled`, `readOnly`, `titleHidden`, `size`
and `style`. It wraps everything in a `Control`, so every part follows the field's hover, focus and press.
`TextInput` keeps its signature and builds a `Field` around a `TextEntry`; it gains `lines` (several lines are the
same field), `readOnly` and `counter`. `SearchField`, and the closed field of `Select` and `TimePicker`, build a
`Field` too, which is what #2573 takes as done. A panel's rows stay #2573's.

Why a component and not a private helper: an app's own control needs the same decoration (Flutter made
`InputDecorator` public for its dropdown, Fluent's `Field` wraps any control, Compose publishes `DecorationBox`), and
the catalog's rule is that a capability is a node around any child.

### D2. The slot: a set of part looks, the sets laid over it, and a field's kinds

```csharp
public sealed record FieldParts   // every member a PartStyle?, with Merge
{ Container, Indicator, Label, Input, Placeholder, Prefix, Suffix, Leading, Trailing, Supporting, Counter }

public sealed record InputTheme
{
    public ControlsTheme? Controls { get; init; }           // the height per size, and #2570's look per size
    public LabelPlacement? LabelPlacement { get; init; }    // Above, Inside, Cutout
    public bool? LabelAlwaysRaised { get; init; }           // Compose's isAlwaysMinimized
    public FieldParts? Rest { get; init; }
    public FieldParts? Error { get; init; }                 // laid over Rest while the field has an error
    public FieldParts? ReadOnly { get; init; }              // laid over while it is read-only
    public InputTheme? Search { get; init; }                // laid over this record for a search field
    public InputTheme? Picker { get; init; }                // laid over this record for a picker's closed field
    public float? Gap { get; init; }                        // between the row's parts
    public float? LabelGap { get; init; }                   // Above: between the label and the container
    public float? SupportingGap { get; init; }              // between the container and the supporting line
    public float? CutoutPadding { get; init; }              // Cutout: the gap beyond each end of the label
    public EdgeInsets? UnlabelledPadding { get; init; }     // the container's padding when the field draws no label inside
    public float? IconInset { get; init; }                  // from the container's edge to a part that leads or ends the row
    // PanelElevation, PanelBorderColor, PanelRowHeight stay until #2573
}
```

- **A state is a diff of the part** (#2568's C1): `Hover`, `Focus`, `Pressed`, `Disabled`, and `Populated` (D3).
- **A condition is a set laid over** (#2568's C3, #2572's shape): `Error`, `ReadOnly`. "Error with focus" is the
  focus diff of the error set's part, which is how Material's file is written: `ErrorFocusLabelColor` is
  `Error.Label.Focus.Foreground`. A set that states a colour and no diff keeps the diff under it, so a language states
  every combination its author does: each of the filled field's 49 colour tokens is one member.
- **Disabled is each part's `Disabled`**: 0.04 on the container's fill, 0.38 on the rest, 0.12 on the outline.
- **A kind is a record laid over** (#2568's C4). `Search` and `Picker` are whole `InputTheme`s, so a search field
  states its own placement and shape. A kind a language has beyond those is a named style of its package:
  `style: MaterialFields.Outlined`.
- **A size** lays #2570's look for the size (`Controls.Container.Of(size)`) over `Rest.Container`: the type, the icon
  and the shape a size states. The order is #2570's five layers. A field has no extra small and no small, as today.
- **The container's height is a floor.** The ladder's height becomes the container's `MinHeight` when the label is
  inside or cut out, or the field has several lines; above with one line it stays as it is unless task 1.4 shows a
  grown text is cut, in which case it becomes a floor there too and the pins move by that one declaration.

`InputTheme`'s fifteen loose members go (the proposal lists them with their lines). This answers the plan's open
question 4: the field's tokens, the most combinations of any file read, are all sayable as members laid over, with
no resolver and no rule of precedence beyond "the nearer set wins, member by member".

### D3, D4 and D7. Populated, a state's type, and an entry's look

Decided in `openspec/changes/a-controls-parts-follow-the-text-it-holds/design.md` (#3010), a slice of its own this field is
written on: `BoxStyle.Populated`
and `Control.Populated`, `StyleDiff.Type`, and an entry that takes its ink, its type and its caret from the part it
is in, with `TextEntry.DrawsPlaceholder` and `.ReadOnly`.

### D5. Where the label sits, and how it moves

`LabelPlacement` is an enum of the vocabulary, append-only: `Above`, `Inside`, `Cutout`, Compose's three names. The
language chooses in its slot, and an instance says another in `style:`. `LabelAlwaysRaised` keeps an inside or cut
out label raised at rest, which shows the placeholder and the affixes of an empty field (Compose's
`isAlwaysMinimized`, Flutter's `FloatingLabelBehavior.always`).

**Above**: the label is in the flow over the container, `LabelGap` from it, at the container's start. Nothing moves.

**Inside and cut out**: the label is laid out ONCE, at its raised place, and its resting place is a transform, so no
state changes layout:

- the field's container is a `Stack`. The label is in a slot `S` positioned over it, from the container's top to its
  bottom, at the start of the row's text;
- **at rest** (not focused, not populated): `S` is translated down by half its own height and the label up by half
  its own (`Transform2D.FractionalTranslate(0, 0.5)` and `(0, -0.5)`), so the label is centred on the container's
  middle, at any text size and any height, as Compose's `Alignment.CenterVertically` puts it. It is in its resting
  type (`Label`'s own);
- **raised** (the `Populated` diff, and the `Focus` diff): `S` is where it was laid out. Inside, the label is at the
  container's top padding; cut out, it is translated up by half its own height (`FractionalTranslate(0, -0.5)`), so it
  is centred on the top edge, Compose's `-(height / 2)`. Its type is `Label.Populated`'s.
- **several lines**: at rest the label is at the top padding plus half a raised line, Compose's rule: `S` is one
  raised line tall and is translated by half itself.
- **cut out, with leading content**: at rest the label is after it and raised it is at the start padding; the travel
  is the leading part's width and the gap, both numbers of the slot.

The component writes the transforms; the theme writes none. A theme states the label's look at rest, its `Populated`
diff (the raised type, a colour if its author has one) and its `Focus` diff (a colour). While focused the label takes
its populated diff and then its focus diff, which is the anatomy's rule ("raised while focused or populated") and
not a value, so the raised type is stated once.

The motion is the label's `Transition`: the transform and the type on the spatial motion, the colour on the effects
motion. That is two motions on one box, which is #2728 (open); until it lands a box has one, so #2728 is ordered
before the Material group and nothing here approximates it.

**The placeholder, the prefix and the suffix** of a field whose label rests inside are parts with opacity 0 at rest
and 1 in their `Focus` and (prefix and suffix) `Populated` diffs; the placeholder's `Populated` diff is 0. With the
label above or always raised they are shown at rest. So a field draws its own placeholder (D7).

**Right to left**: every place is said from the start. The slot, the paddings and the cutout mirror as `EdgeInsets`
and `Positioned` do; task 1.6 measures whether a `Transform2D`'s x is the reading direction's, and if it is physical
the component writes the cut out label's horizontal travel for the direction it builds in.

**A label too long**: one line with an ellipsis in both places (`ContentStyle.MaxLines = 1`). At rest its width is
the row's text width; raised and cut out, the container's width less both paddings, as Compose constrains it, so the
gap never reaches a corner. **No label**: no slot, no gap, the container takes `UnlabelledPadding`, and the field is
named by `semanticLabel` as today.

### D6. A border leaves a gap for a child that sits on it: `Border.Cutout` and `BorderCutout`

**#3011 takes this decision** (`openspec/changes/a-border-leaves-a-gap-for-a-child-that-sits-on-it`), with its measures.
`Field` uses it: `Cutout` on the container's `Populated` and `Focus` borders when the placement is `Cutout`, and
`BorderCutout(label, CutoutPadding)` around the label. `ThemeBorder` does not state it: a gap is anatomy, added by
`Field`.

### D8. What each language states

**`PhotonTheme`**, what the fields draw today, as data: `LabelPlacement = Above`; `Rest.Label` in the `Label` role
and `TextSecondary`; `Rest.Container` on `Surface` with a 1dp `BorderStrong` border and the medium shape, whose
`Focus` is a 2dp border in the primary colour and whose `Disabled` is `SurfaceSubtle`; `Error.Container`'s border in
the destructive colour at rest and under focus; `Rest.Leading`, `.Prefix` and `.Suffix` in `TextMuted`;
`Rest.Supporting` in the `Caption` role and `TextMuted`, destructive in `Error`; `Search` a pill on `SurfaceSubtle`
with no label; `Picker` with its padding of 12 and gap of 8. The focused border no longer moves the padding by hand:
a state's border takes no room (#712). `docs/design/tokens.json` gains the recipes.

**`MaterialTheme`**, the filled field, every value from `FilledTextFieldTokens.kt` at 41.1.19 unless marked:

| Part | Rest | Hover | Focus | Error (rest, hover, focus) | Disabled |
|---|---|---|---|---|---|
| Container | `SurfaceContainerHighest`, `CornerExtraSmallTop` (4, 4, 0, 0), 56 high at least (its 280 of width yields to a narrower parent, G10), padding 16 by 8 with a label and 16 without (`TextFieldDefaults`) | | | | `OnSurface` at 0.04 |
| Indicator | 1dp `OnSurfaceVariant` | 1dp `OnSurface` | 2dp `Primary` | `Error`, `OnErrorContainer`, `Error` | 1dp `OnSurface` at 0.38 |
| Label | `BodyLarge`, `OnSurfaceVariant`; raised `BodySmall` (Material Web's `label-text-populated-size`, Compose's `lerp`) | `OnSurfaceVariant` | `Primary` | `Error`, `OnErrorContainer`, `Error` | `OnSurface` at 0.38 |
| Input | `BodyLarge`, `OnSurface`, caret `Primary` | `OnSurface` | `OnSurface` | `OnSurface`; caret `Error` | `OnSurface` at 0.38 |
| Placeholder | `BodyLarge`, `OnSurfaceVariant` | same | same | same | `OnSurface` at 0.38 (`TextFieldDefaults`) |
| Prefix, Suffix | `BodyLarge`, `OnSurfaceVariant`; 2dp between an affix and the text | same | same | same | `OnSurfaceVariant` at 0.38 (`TextFieldDefaults`) |
| Leading | 24dp, `OnSurfaceVariant`, 12dp from the edge and 16dp before the text | same | same | `OnSurfaceVariant` in all three | `OnSurface` at 0.38 |
| Trailing | 24dp, `OnSurfaceVariant`, 12dp from the edge and 16dp after the text | same | same | `Error`, `OnErrorContainer`, `Error` | `OnSurface` at 0.38 |
| Supporting and counter | `BodySmall`, `OnSurfaceVariant`, 4dp under the container, 16dp from each side | same | same | `Error` in all three | `OnSurface` at 0.38 |

`MaterialFields.Outlined`, from `OutlinedTextFieldTokens.kt`, a style an instance takes over the filled field: no fill,
no indicator, `CornerExtraSmall` (4), an outline of 1dp `Outline` drawn over the box (`Overlay`), `OnSurface` hovered,
3dp `Primary` focused, `Error`, `OnErrorContainer` and 3dp `Error` in error, `OnSurface` at 0.12 disabled; the label
hovered `OnSurface`, and `OnErrorContainer` hovered in error; `LabelPlacement = Cutout`, `CutoutPadding = 4`; padding 16
on every side; the rest as the filled field.

No author states a look for a read-only field, so the theme states none and a read-only field is drawn as one at rest.

Motion. Compose moves the field on springs (`FastSpatial` for the label, `FastEffects` and `SlowEffects` for colour and
alpha), which the vocabulary cannot state (#2465, #341), so the fields take Material Web's curves and times
(`field/internal/field.ts` and `_content.scss`): the label's travel, type and colour, and the colour of the container,
the line, the icons and the supporting line, over 150ms on `EASING.STANDARD` (0.2, 0, 0, 1), which `easing-emphasized`
is too; the placeholder and the affixes fade in over 83ms after 67ms, and out over 83ms at once.

Material's search field is its search bar (`SearchBarTokens.kt`): 56dp, `CornerFull`, `SurfaceContainerHigh`, the
input and the supporting text in `BodyLarge`, `OnSurface` and `OnSurfaceVariant`, a 24dp leading icon in `OnSurface`
and trailing in `OnSurfaceVariant`, 16dp at each end, and `ContainerElevation` `Level3`, which Compose's
`SearchBarDefaults` draws at `Level0` (Open 2: the token file is the specification).

A picker's field is the text field its menu anchors to (`ExposedDropdownMenu.kt`): the SDK's picker states its own
type, padding, outline and disabled fade, so Material's picker states each of them back to the filled field's.

**Cura**, the brand's measure, a theme and nothing else:

```csharp
Input = new InputTheme { Rest = new FieldParts {
    Container = new PartStyle { Background = white },
    Label = new PartStyle
    {
        Type = new TypeStyle(16f, 22f, FontWeight.Bold, 0f, TypeScaling.Linear(1f, 2f)),
        Foreground = ColorRole.TextPrimary,
    } } }
```

### D9. What a screen reader hears

Unchanged by where the label is drawn. The title still names the entry through its `LabelPart` (or the field is
named by `semanticLabel`), the supporting line still describes it through its `DescriptionPart` around the
`LiveRegion`, and an error still marks the entry invalid. The placement moves a box, never a part's reach: `Field`
keeps the label's part where the walk reaches the entry and nothing else, and the trailing content's own controls
keep their own names. The placeholder a field draws is excluded from the tree and announced by the entry. The reading
order is label, entry, supporting line in every placement. Task 1.9 reads `openspec/specs/catalog-customization`'s
rule for a part's reach against a label inside the container, on both targets, before the component is written.

## Gaps this found, each a change of the SDK

| # | The gap | Evidence | The change | Where |
|---|---|---|---|---|
| G1 | Nothing tells that a control holds text | D3; Compose's `UnfocusedNotEmpty`, Material Web's `populated`, Flutter's `isEmpty` | `BoxStyle.Populated`, `PartStyle.Populated`, `Control.Populated` | #3010 |
| G2 | A state cannot change a text's type | `StyleDiff.cs`; Compose's `lerp(bodyLarge, bodySmall, …)` | `StyleDiff.Type`, `PartDiff.Role` and `.Type` | #3010 |
| G3 | A border cannot leave part of a side undrawn | `Border.cs`; Compose's `outlineCutout`, Flutter's `gapPadding` | `Border.Cutout`, `BorderCutout` | #3011 |
| G4 | An entry's type is a role of ten, its caret and its placeholder the theme's one colour | `TextEntry.cs`, `ThemeStylesheet.cs` (`::placeholder`); `CaretColor = Primary`, `ErrorFocusCaretColor = Error` | #3010's D7 | #3010 |
| G5 | A box glides every channel on one motion | Compose's label: travel on `FastSpatial`, colour on `FastEffects` | #2728, closed | before group 8 |
| G6 | A state cannot say the motion INTO it apart from the motion out | Compose's placeholder (in slow, out fast); Fluent's focus line (`durationNormal` in, `durationUltraFast` out) | `StyleDiff.Transition`: the motion while the state is entered, the box's own when it leaves | #3012, closed |
| G7 | A flat hover colour is never drawn by Compose, and its focus width differs from its tokens | `TextFieldColors` has no hovered colour; `FocusedBorderThickness = 2.dp` against `FocusOutlineWidth = 3.0.dp` | none of ours: Open 2 | |

## Each target, and what holds it

| | The web | Photon | Email | The guard |
|---|---|---|---|---|
| Parts and sets | a part look becomes a `BoxStyle`, lowered as today | read directly | read directly, at rest | the census: the family's baseline holds only kept entries; `ThemeSlotsTests` (every member crosses and merges) |
| `Populated` | a rule on the control's selector | the control's state | none | `StyleCoverageSuite` enumerates `BoxStyle.Populated` on every realizer; a browser test loads a field with a value with scripts off and reads the label's rectangle; a Photon frame of the same |
| A state's type | four declarations in the state's rule | shaping at the state's style | none | `StyleCoverageSuite` for `StyleDiff.Type`; a cross-pin of the label's line box at rest and raised |
| The gap | three pieces | the band less an interval | the whole border | `IVisualNodeVisitor` (a realizer that does not visit `BorderCutout` does not compile); `StyleCoverageTests` for `Border.Cutout`; a golden with a pixel asserted in the gap, 3dp inside each end and 1dp outside |
| The label's two places | transforms in the states' rules | the same diffs | above | a cross-pin of the label's rectangle in six cells (three placements, rest and raised) on both targets, at the standard text size and at 1.5 |
| Material's fields | | | | one golden both targets are compared with (`scripts/check-cross-target-goldens.cs`): filled and outlined, at rest, hovered, focused, populated, in error, in error with focus and disabled, each cell with a pixel asserted on the indicator or the outline, the label and the container |
| The name and the description | | | | the accessibility tree of a field in each placement is the tree of the field above, on both targets |
| No rebuild | | | | a test counts `TextInput`'s builds across a focus and a keystroke: none |

**What a target itself cannot do.** Nothing new. An email draws no state. Not measured: Safari.

## The surface that moves

The proposal's Impact lists every line. Beside the C#: `shared/theme-slots.ts`, `shared/theme-bridge.ts`,
`shared/nodes.ts`, `shared/lowering/styles.ts`, the generated design system and the enum unions (`LabelPlacement`),
`EnumValueAbiTests`' baseline (one enum, one node kind), the bridge's pinned JSON, the variant matrix's and the
transpiled pins for the field family, `part-style-mirror.baseline.txt`, `adopt-config.baseline.txt`,
`factory-knobs.baseline.txt`, the served runtime's delta, `docs/design/tokens.json`.

Under `PhotonTheme` a field lowers to the markup it lowered to, less what the design changes on purpose, each read
in the pins' diff: the `Control`'s class on the field's host; the focus and hover as rules where a rebuild wrote
inline values; the padding no longer compensated under focus; the placeholder as a part where `Field` draws it.

## Measured, and not

Read, not measured: everything above. To measure, each a task of group 1 whose answer is written here before the
group that rests on it starts: 1.2 a space as a placeholder and an autofilled value under `:placeholder-shown`; 1.3
a state's type reaching the text; 1.4 a field at twice the text size; 1.5 and 1.7 Photon's frame; 1.6 the direction
of a transform's x; 1.8 the gap's two techniques; 1.9 the part's reach.

Measured on 2026-12-27, on the base this slice is built on (#2570, #2728, #3010 and #3011 in the tree):

- **1.4, a field at twice the text size.** A field above with one line is not cut at twice the text size. On Photon the
  entry's line box grows to 48 while a medium field keeps its 40 (a large one its 48); in Chrome at a 32px root font the
  same numbers, `overflow: visible`, and the glyphs inside the border (a picture of the medium field, ascent and
  descent within the 40). So the single line above keeps `Height`, and the pins move by no such declaration. The floor
  is what a label inside or cut out, or several lines, take.
- **1.6, a transform's x.** Physical on both targets: `TokenCss.Transform` writes `translate(x, y)` as it is under a
  right-to-left direction (`ATranslationsXIsPhysicalTests`), and Photon draws it as it is and lays a frame left to right.
  A cut out label's horizontal travel is therefore written for the direction the component builds in, which is right on
  the web and wrong on a right-to-left Photon frame until Photon mirrors its layout.
- **1.9, a part's reach.** Inside one control, a label inside the container names the entry at the node the two share,
  and the supporting line outside it then found no control left to describe: the description was lost on both targets
  (`AFieldsPartsNameAndDescribeItsEntryTests`, seen failing with `Description = null` before the change). The rule
  widens inside a `Control` alone: a name and a description are two channels there.

## Changed while it was built

Read on the base this slice is written on, with #2570, #2728, #3010 and #3011 in the tree.

- **`Field` takes three parameters more than D1 writes.** `titleNames`, false where the input is named by its
  `semanticLabel`, so the title is drawn and names nothing, as before; `multiline`, which keeps the parts' text on as
  many lines as it has and holds the row to the top; and `containerBuilder`, which wraps the container alone, so a
  picker's trigger and panel anchor on the surface and not on the label or the supporting line.
- **The height floor is a strut.** A box that only states a minimum leaves a short row at its top, so a floored field
  holds its row in a stack over a strut of the ladder's height less the padding. A single line under a label above keeps
  `Height`, which 1.4 shows is enough.
- **The slot gains three members D2 does not name.** `MultilinePadding` (several lines), `UnlabelledPadding` and
  `Upload`: `FileUpload`'s area read the slot's fill, border and radius, so it takes them from a kind of its own,
  laid over the slot as `Search` and `Picker` are.
- **A picker's disabled field** states its surface and 0.38 in its own recipe, where it read the theme's
  `DisabledOpacity`; its keyboard focus states the 1dp border it has at rest, and its pointer hover the primary.
- **1.9 widened the naming rule** inside a `Control`: a name and a description are two channels there.
- **A nested control's picture is the outer one's** (`Simulated`): a picture of a search field is the field's and no
  longer its clear button's. A real press still fills the button.
- **What moves besides the look**: the keyboard on a trailing button lights the field's border, and the pointer over a
  picker's open panel hovers its field, both now inside the field's `Control`.
- **Two gaps of the SDK the field met.** A lambda's parameter of a class the runtime provides crossed untyped, so a
  lambda handed to a transpiled component's constructor failed the runtime's `tsc`; eqc annotates it with the twin. The
  twin of `ContentStyle.Merge` answered only the hydrated shape; it answers a `ContentStyle` for two of them.
- **Several lines are a field of one and the lines below its first** (#2836, #3198, on `main` since this design was
  written). `MultilinePadding` null, which is the SDK's look, derives the top and the bottom from what a field of one line
  keeps around its line inside its border. A new member, `MultilineAlign`, says where the leading and the trailing part
  stand: null beside the first line, `Center` in the middle of them all, which Material states since Compose centres both
  icons over the height (`Alignment.CenterVertically.align(leadingPlaceable.height, height)`). A prefix and a suffix are
  always on the first line, as Compose lays them at the text's top padding. The padding is the control's own box's, so a
  field given more lines while somebody types in it keeps its element. [`TextFieldImpl.kt`](https://github.com/androidx/androidx/blob/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/internal/TextFieldImpl.kt),
  `androidx-main`, read on 2026-12-30.
- **Several lines rest the label by Compose's two rules, not one.** Cut out, at the top padding
  (`OutlinedTextFieldMeasurePolicy`, `else -> topPadding`); inside, at the top padding and half a raised line
  (`TextFieldMeasurePolicy`, `topPaddingValue + minimizedLabelHalfHeight`), as D3 writes. [`TextFieldImpl.kt`](https://github.com/androidx/androidx/blob/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/internal/TextFieldImpl.kt),
  `androidx-main`, read on 2026-12-27.
- **The label rests under the entry** in the field's stack, so a press on the label's upper part above the entry's box
  does not focus it. **A press on a part of the control that nothing inside takes is its one entry's**, on both targets
  and under every theme: Compose's decoration box widens the field's hit area to the whole decoration
  (`TextFieldDecorator`), and Material Web's field delegates the focus of its container to the input. A `Control` that
  holds two entries gives it to neither, a control nested in it answers for its own, and a press on a button or a link
  stays theirs. Photon takes it before the press is read as one on empty space; the browser on the control's `mousedown`,
  putting the caret at the side of the text the press is on.
- **The stack over an indicator hugs a floored field.** It asked for `Fill`, which a browser resolves to the row's own
  height and Photon to the parent's: no theme had stated an indicator under a label inside before Material's.
- **The upload area keeps the fields' corners.** `Upload` states its surface alone: a shape named there drops the
  radius the slot's container states (`PartStyle`'s merge), which moved the area from Md to Large on Photon and from 4
  to 16 under Material.
- **The census reads the slot in two more ways.** A kind of the slot is a record of the slot's own type, which the
  census's walk follows once. The label's placement is a choice that changes the shape of what is drawn, and a node of
  one shape has no partner in another, and so does a part no theme states (the indicator), which a moved theme then
  draws. So for each enum the slots state the census asks once more, moving only what the theme states, all but that enum,
  and a record under which nothing moves is left as stated.

## Open, the owner's

Each answered with the recommendation written beside it (2026-12-26).

1. **The slice's size.** By this design it is over 13 points. Three pull requests, in the tasks' order: (a) the populated
   state, a state's type and the entry's look, 8 points, a style primitive under #2451, which is #3010 and its own
   change; (b) group 3, the border's gap, 5 points, under #2451; (c) groups 4 to 9, `Field`, the slot and the three
   themes, 13 points, #815 itself. Each leaves `main` whole.
2. **Which of Google's two sources wins where they differ.** The token file at the pinned version is the specification
   (3dp outline, 2dp indicator, the hover tokens drawn), as #2570 decided for the button's outline, and #1045 pins the
   version. The token file states `FocusOutlineWidth = 3.0.dp` where Compose draws `FocusedBorderThickness = 2.dp`, and
   Material Web's current tokens state 2px for the outline and override the filled indicator to 3px.
3. **`Field` as a public component, and its name.** Yes, `Field`.
4. **`TextInput(lines: …)`** in this slice. Yes.
5. **The names**: `Populated`, `LabelPlacement` and its three, `FieldParts`, `Supporting`, `BorderCutout`,
   `Border.Cutout`, `DrawsPlaceholder`.
6. **`Stepper`'s 13 census lines** move with #814, retagged in this change's first commit.
7. **`Select`'s panel**: retagged to #2573; this change takes the closed field alone.

- **The room a part states is drawn.** `Field` wrote the label's padding over with the label gap, and the supporting
  line's and the count's with the supporting gap; both are added now. The container's `Width` is the field's (Spectrum's
  field is 240px wide, `--spectrum-textfield-width`) and its `Height` replaces the ladder's, as a button's does.
- **The fields' ladder reaches the field whole**, layer by layer (the SDK's recipes, the theme's slot, the instance's
  style, a kind's record of each over its own): the size's container over the field's, its type over what the field
  writes, its icon size over its glyphs, and `PaddingX`, `Gap` and `OutlineWidth`. A search field and a picker hand
  `Field` their instance's style and name their kind, so each layer's kind is laid over that layer. The theme's own
  ladder is a button's and gives a field its height alone, as it did.
- **What a layer states, beside what it carries.** A padding or a gap a layer's look states comes before its ladder's. The
  SDK's and the instance's records are read as they are written, so an instance that restates the theme size's value keeps
  it over its own ladder. A theme's record carries the SDK's values (`With` lays a slot over them), so in a theme's layer a
  value equal to the one beneath cannot be told apart from a carried one and is read as unsaid: that layer's ladder is
  drawn. A search field's clear button is built from the trailing part as `Field` lays it, so its glyph and its height
  follow the same order as every other part.
- **Material's 280dp is not stated.** `TextFieldDefaults.MinWidth` is a `defaultMinSize`, which a parent that offers less
  overrides, and a field here takes the width its parent offers. A minimum of the vocabulary (`BoxStyle.MinWidth`) holds
  whatever the parent offers, so stating it would only ever act where Compose's yields: two Material fields side by side
  on a phone would overflow.
- **A panel takes the field's top corners**, so a filled field's squared bottom does not reach the menu under it.
- **A field with no label on one line keeps its own height**: `UnlabelledPadding` gives it its sides, and the container's
  padding holds its height, so a trailing button does not grow a 56dp field; over several lines it is taken whole.
- **The sides a nearer layer states for the container are the field's sides in every case**: `UnlabelledPadding`,
  `MultilinePadding` and `IconInset` hold until one does, so an instance's padding of 30 is 30 with no label, over several
  lines and beside an icon, where the theme's case drew its own. The top and the bottom of several lines stay their case's.

## Gaps found by Material's group

| # | The gap | Evidence | What Material draws here |
|---|---|---|---|
| G8 | A motion is a curve and a time, never a spring | Compose moves the field on springs (`StandardMotionTokens.kt`) | Material Web's curves and times (#2465, #341) |
| G9 | A part could not say an inset from the container's edge smaller than the text's | Material Web's `with-leading-icon-leading-space` 12px; Compose centres a 24dp icon in a 48dp box (`textFieldHorizontalIconPadding`, half of 48 less 24) | closed here: `InputTheme.IconInset`, 12 |
| G10 | A minimum width that yields to a narrower parent cannot be said (#3379) | Compose's `defaultMinSize` | none: a field takes what its parent offers, and in a parent that hugs it is as wide as its content where Compose's is 280 |
| G11 | A control's room to press takes no part in the layout (#3380) | Compose's `minimumInteractiveComponentSize`: an icon button's box of 40 is 4 from a field's edge | the button 12 from the edge, its glyph 20, where a plain icon's is 12 |

## Sources, each read on 2026-12-26, and Material's token files again on 2026-12-29

- Compose Material 3 at `androidx-main`, tokens version 41.1.19, under
  <https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/>:
  `tokens/FilledTextFieldTokens.kt`, `tokens/OutlinedTextFieldTokens.kt`, `tokens/SearchBarTokens.kt`,
  `tokens/TypeScaleTokens.kt`, `tokens/ShapeTokens.kt`, `tokens/StandardMotionTokens.kt`,
  `tokens/ExpressiveMotionTokens.kt`, `tokens/MotionTokens.kt`, `TextFieldDefaults.kt`, `TextField.kt`,
  `OutlinedTextField.kt`, `internal/TextFieldImpl.kt`
- Flutter at `master`: <https://raw.githubusercontent.com/flutter/flutter/master/packages/flutter/lib/src/material/input_decorator.dart>,
  <https://raw.githubusercontent.com/flutter/flutter/master/packages/flutter/lib/src/material/input_border.dart>
- Material Web at `main`, under <https://raw.githubusercontent.com/material-components/material-web/main/>:
  `tokens/_md-comp-filled-text-field.scss`, `tokens/_md-comp-outlined-text-field.scss`,
  `tokens/versions/v0_192/_md-comp-filled-text-field.scss`, `tokens/versions/v0_192/_md-comp-outlined-text-field.scss`,
  `field/internal/_outlined-field.scss`, `field/internal/field.ts`, `field/internal/_content.scss`
- Fluent UI React v9: <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/react-components/react-input/library/src/components/Input/useInputStyles.styles.ts>,
  <https://raw.githubusercontent.com/microsoft/fluentui/master/packages/react-components/react-field/library/src/components/Field/useFieldStyles.styles.ts>
- Carbon: <https://raw.githubusercontent.com/carbon-design-system/carbon/main/packages/styles/scss/components/text-input/_text-input.scss>
- Polaris: <https://raw.githubusercontent.com/Shopify/polaris/main/polaris-react/src/components/TextField/TextField.module.css>,
  <https://raw.githubusercontent.com/Shopify/polaris/main/polaris-react/src/components/Labelled/Labelled.tsx>
- Apple: <https://developer.apple.com/tutorials/data/design/human-interface-guidelines/text-fields.json>,
  <https://developer.apple.com/tutorials/data/documentation/swiftui/textfieldstyle.json>
- .NET MAUI: <https://raw.githubusercontent.com/dotnet/maui/main/src/Controls/src/Core/Entry/Entry.cs>,
  <https://raw.githubusercontent.com/dotnet/maui/main/src/Controls/src/Core/InputView/InputView.cs>
- MDN, `:placeholder-shown`: <https://developer.mozilla.org/en-US/docs/Web/CSS/Reference/Selectors/:placeholder-shown>

Not read: <https://m3.material.io> (it needs a script to show a page); Fluent UI Blazor's text field (404 at the
path tried); MUI's outlined input; a container height or a padding in Material's token files, which state none (the
56dp, the 16dp and the 8dp are Compose's and Material Web's); any Apple number; Carbon's fluid text input beyond its
component's file name.
