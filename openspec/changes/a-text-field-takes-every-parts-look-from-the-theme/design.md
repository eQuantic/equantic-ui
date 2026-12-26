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

### D3. A control's parts follow whether its entry holds text: `Populated`

The label's place depends on two facts: the focus, which the `Control` already tells, and whether the field holds
text, which nothing tells. Three ways were weighed:

1. The component rebuilds when the text becomes empty or stops being so. It needs a handler on every field, shows a
   field typed into before the page's code runs with its label over the text once the focus leaves, and never sees a
   value the browser fills in.
2. The component passes a boolean it computed. The same, and a field nobody rebuilds is wrong.
3. **The realizer tells it, as it tells a focus.** Taken.

`BoxStyle.Populated` is a `StyleDiff` applied while the control the box is inside is populated, and
`PartStyle.Populated` its mirror. A control is populated while a `TextEntry` it holds (and no control nested in it
holds) has text, or as its `Control` says: `Control(child, disabled, populated)`, where `populated` is null (follow
the entries), true or false (a `Select` with a value, an app's own control). The order, member by member: the box's
own style, `Scrolled`, `Collapsed`, **`Populated`**, `Hover`, `Focus`, `Pressed`. It is what a field IS, so it lies
under what the pointer and the keyboard do. A disabled control still shows it: a disabled field with a value keeps
its label raised.

It is general: a clear button shown only while there is something to clear (`SearchField` rebuilds for it today), a
send button that wakes when a message has text, a placeholder, an affix.

- **The web**: a rule on `.eq-control:has(:is(input, textarea):not(:placeholder-shown))`, held to the nearest control
  as the focus rule is, and on a class for the stated form. No script, so first paint equals hydration: the browser
  reads the `value` the server wrote. `:placeholder-shown` is Baseline since January 2020 (MDN). It needs a
  placeholder to be present, so an entry inside a control with a populated diff always writes one, a single space
  when it has none. Not measured: that a space counts as shown in every engine, and what an autofilled value
  matches; task 1.2 measures both in Chrome and Firefox, and the WebKit answer on the delivery's runner.
- **Photon**: the control's state gains the fact from the entry's editing value, each frame, carried to its parts as
  the focus is. `Simulated` needs nothing: a picture of a populated field is a field with a value.
- **Email**: no state. A field in an email is drawn at rest, the fence #2451's ladder already has.

### D4. A state changes a text's type: `StyleDiff.Type`

`StyleDiff.Type` is a `TypeStyle?` that replaces, while the state is active, the type the box hands down to the text
inside it (`ContentStyle.Type` and `.Role`). `PartDiff` mirrors it as `Role` and `Type`, a style winning over a role
as in `PartStyle`. It glides on the geometry channel (`StyleChannels.Size`), as the corners and the size of #2569
do, since `All` is a pinned number.

Why not a scale: a scaled label is not its author's raised label (Prior art, Flutter). Compose sets the text again at
each frame in the interpolated style, and so does this: the size, the line height and the tracking interpolate, and
the weight interpolates as a number and is drawn at the nearest weight the face has.

- **The web**: `font-size`, `line-height`, `letter-spacing` and `font-weight` in the state's rule, on the box, under
  the same selectors as its other members. Task 1.3 measures that a text which states no type of its own takes them
  from the box, and what the atomizer must write when it does not.
- **Photon**: the text of a box in a state is shaped at the state's style, and at the interpolated style while it
  glides; a label is one short line, and task 1.5 measures the frame.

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

The outlined field's outline is not drawn behind its raised label. A patch of the ground's colour behind the label
is not it: Material's outlined field has no fill, so the ground is whatever is behind the field.

- `BorderCutout(child, padding)` is a node, a wrapper like `LabelPart`: it lays out as its child and marks it as what
  the border of the nearest box around it makes way for.
- `Border.Cutout` is a `bool` of the border value. A border that states it is not drawn, on the side the marked
  child's laid out rectangle lies across, along that rectangle grown by `padding` at each end. A box whose border
  states it and holds no marked child is refused where the box is built.
- A state's border is the whole border (#712's D4), so the gap is a state's: the resting outline has none, and the
  outline of the `Populated` and the `Focus` diffs has one. Between the two the gap's length glides from nothing to
  whole, on the box's transition, on the geometry channel.
- The rectangle is the LAID OUT one, before any transform. By D5 the label is laid out at its raised place, so the
  gap is where the label will be; while its type glides its laid out width does, so the gap is that width times the
  progress, which is Compose's rule.
- `ThemeBorder` does not state it: a gap is anatomy, added by `Field` when the placement is `Cutout`, with the slot's
  `CutoutPadding`.

- **Photon**: the border's band is drawn less a rectangle, Compose's `ClipOp.Difference`: the band's command gains
  the interval of one side it leaves out. Task 1.7 measures the frame against #712's band.
- **The web**: CSS has no border with a gap. The author's own answer is Material Web's: the outline in three pieces,
  the middle one as wide as the label it holds, its top line scaled away. The realizer writes a box whose border
  states a cutout as those pieces, from the border's sides, the corners and the marked child, with the state's rules
  on them; no script. Mid glide the web's gap is the raised label's width times the progress (Material Web's and
  Flutter's rule) where Photon's is the gliding width times the progress (Compose's): the ends are equal, and the
  golden asserts the ends and that the gap only grows. Task 1.8 measures the three pieces in Chrome and Firefox
  against a `fieldset` with a `legend`, the other technique known (not read: MUI's source), and the design records
  which is written.
- **Email**: a border with a cutout is drawn whole; its fence is #2451's.

### D7. An entry takes its look from the part it is in

- `TextEntry` takes its ink (`BoxStyle.Foreground`) and its type (`ContentStyle.Role` and `.Type`) from the box
  around it, as a `Text` does (`openspec/specs/content-defaults`). Its `role` becomes `TypeRole?`: null is the box's,
  and then `BodyL`.
- `ContentStyle.Caret` is the colour of the caret of an entry inside, and `PartStyle.Caret` its mirror, a
  `ThemeColor`. Material's caret is `Primary`, and `Error` in a field with an error, which is the error set's
  `Input.Caret`.
- `TextEntry.DrawsPlaceholder` (true by default). `Field` passes false and draws the placeholder as a part, so a
  state can show and hide it and a theme can state its type and ink; the entry still announces it as its
  placeholder. `theme.Placeholder` stays the ink of an entry that draws its own.
- `TextEntry.ReadOnly`: the text can be selected and not changed, and the entry says so to a screen reader.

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
| Container | `SurfaceContainerHighest`, `CornerExtraSmallTop` (4, 4, 0, 0), minimum 56 by 280, padding 16 by 8 (16 with no label) (Compose) | | | | `OnSurface` at 0.04 |
| Indicator | 1dp `OnSurfaceVariant` | 1dp `OnSurface` | 2dp `Primary` | `Error`, `OnErrorContainer`, `Error` | 1dp `OnSurface` at 0.38 |
| Label | `BodyLarge`, `OnSurfaceVariant`; raised `BodySmall` (Material Web's `label-text-populated-size`, Compose's `lerp`) | `OnSurfaceVariant` | `Primary` | `Error`, `OnErrorContainer`, `Error` | `OnSurface` at 0.38 |
| Input | `BodyLarge`, `OnSurface`, caret `Primary` | `OnSurface` | `OnSurface` | `OnSurface`; caret `Error` | `OnSurface` at 0.38 |
| Placeholder, Prefix, Suffix | `BodyLarge`, `OnSurfaceVariant`; 2dp between an affix and the text | | | | |
| Leading | 24dp, `OnSurfaceVariant` | same | same | `OnSurfaceVariant` in all three | `OnSurface` at 0.38 |
| Trailing | 24dp, `OnSurfaceVariant` | same | same | `Error`, `OnErrorContainer`, `Error` | `OnSurface` at 0.38 |
| Supporting | `BodySmall`, `OnSurfaceVariant`, 4dp under the container, 16dp from each side | same | same | `Error` in all three | `OnSurface` at 0.38 |

`MaterialFields.Outlined`, from `OutlinedTextFieldTokens.kt`: no fill, `CornerExtraSmall` (4), an outline of 1dp
`Outline` drawn over the box (`Overlay`), `OnSurface` hovered, `Primary` focused, `Error`, `OnErrorContainer` and
`Error` in error, `OnSurface` at 0.12 disabled; the label hovered `OnSurface`; `LabelPlacement = Cutout`,
`CutoutPadding = 4`; padding 16 on every side; the rest as the filled field.

Motion, from `TextFieldImpl.kt` and `StandardMotionTokens.kt`: the label's travel and type on `FastSpatial` (0.9,
1400), every colour, the prefix and the suffix on `FastEffects` (1.0, 3800), the placeholder in on `SlowEffects`
(1.0, 800) and out on `FastEffects`.

Material's search field is its search bar (`SearchBarTokens.kt`): 56dp, `CornerFull`, `SurfaceContainerHigh`, the
input and the supporting text in `BodyLarge`, `OnSurface` and `OnSurfaceVariant`, a 24dp leading icon in `OnSurface`
and trailing in `OnSurfaceVariant`, 16dp at each end.

**Cura**, the brand's measure, a theme and nothing else:

```csharp
Input = new InputTheme { Rest = new FieldParts {
    Container = new PartStyle { Background = white },
    Label = new PartStyle { Type = new TypeStyle(16f, 22f, FontWeight.Bold), Foreground = ColorRole.TextPrimary } } }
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
| G1 | Nothing tells that a control holds text | D3; Compose's `UnfocusedNotEmpty`, Material Web's `populated`, Flutter's `isEmpty` | `BoxStyle.Populated`, `PartStyle.Populated`, `Control.Populated` | this change, group 2 |
| G2 | A state cannot change a text's type | `StyleDiff.cs`; Compose's `lerp(bodyLarge, bodySmall, …)` | `StyleDiff.Type`, `PartDiff.Role` and `.Type` | this change, group 2 |
| G3 | A border cannot leave part of a side undrawn | `Border.cs`; Compose's `outlineCutout`, Flutter's `gapPadding` | `Border.Cutout`, `BorderCutout` | this change, group 3 |
| G4 | An entry's type is a role of ten, its caret and its placeholder the theme's one colour | `TextEntry.cs`, `ThemeStylesheet.cs` (`::placeholder`); `CaretColor = Primary`, `ErrorFocusCaretColor = Error` | D7 | this change, group 2 |
| G5 | A box glides every channel on one motion | Compose's label: travel on `FastSpatial`, colour on `FastEffects` | #2728, open | before group 8 |
| G6 | A state cannot say the motion INTO it apart from the motion out | Compose's placeholder (in slow, out fast); Fluent's focus line (`durationNormal` in, `durationUltraFast` out) | `StyleDiff.Transition`: the motion while the state is entered, the box's own when it leaves | a new slice under #2451, proposed; before group 8 |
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

## Open, the owner's

1. **The slice's size.** By this design it is over 13 points. Recommended: three pull requests under #815's
   OpenSpec change, in the tasks' order: (a) groups 1 and 2, the populated state, a state's type and the entry's
   look, 8 points, a style primitive under #2451; (b) group 3, the border's gap, 5 points, under #2451; (c) groups 4
   to 9, `Field`, the slot and the three themes, 13 points, #815 itself. Each leaves `main` whole.
2. **Which of Google's two sources wins where they differ.** The token file states `FocusOutlineWidth = 3.0.dp` and
   Compose draws `FocusedBorderThickness = 2.dp`; Material Web's current tokens state 2px for the outline and
   override the filled indicator to 3px with a note that the tokens will follow. Compose draws no hover colour at
   all. Recommended: the token file at the pinned version is the specification (3dp outline, 2dp indicator, the
   hover tokens drawn), as #2570 decided for the button's outline, and #1045 pins the version.
3. **`Field` as a public component, and its name.** Recommended: yes, `Field` (Fluent's word, and what the catalog
   calls the thing). The alternative is a helper only the catalog reaches, which leaves an app's own control with no
   label, error or indicator of its language.
4. **`TextInput(lines: …)`** in this slice. Recommended: yes; Material's several-line field is the same component,
   and the label's rule for several lines needs a component to hold it to.
5. **The names**: `Populated` (Material Web's word; Compose says "not empty"), `LabelPlacement` and its three,
   `FieldParts`, `Supporting` (Material's "supporting text"; today's `CaptionRole`), `BorderCutout`, `Border.Cutout`,
   `DrawsPlaceholder`.
6. **`Stepper`'s 13 census lines** are tagged `#815` and its slot is `SegmentedTheme`. Recommended: they move with
   #814, retagged in this change's first commit.
7. **`Select`'s panel**: its rows' looks are tagged `#815`. Recommended: retagged to #2573, which owns the pickers'
   panels; this change takes the closed field alone.

## Sources, each read on 2026-12-26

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
  `field/internal/_outlined-field.scss`, `field/internal/field.ts`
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
