# Proposal

Closes #815, slice 7 of `docs/design-systems/2452-every-component-takes-its-look-from-the-theme.md`, a sub-issue of
feature #2452 of epic #1035. It lands before the 1.0 tag by the owner's decision of 2026-12-21: it removes members of
`InputTheme`, a contract record. It lands after #712 (the border it is written on), #2602 (the `Control` node) and
#2570 (a size's look and the theme's default size), and its Material proof needs #2571 (a 24dp icon) and #2728 (a
motion per channel).

**#3010 takes the first part** (`openspec/changes/a-controls-parts-follow-the-text-it-holds`): the populated state, a
state's type and an entry's look, with their public surface. What this proposal says of them below is delivered there.

## Why

A text field has one anatomy and writes most of its look itself. Measured on the branch as cut (`582ad3786`):

- `TextInput` writes its label's colour (`TextSecondary`), its focused border (`Colors(Primary).Base`), its error's
  border and line (`Colors(Destructive).Base`), its glyph's and its affixes' colour (`TextMuted`) and its entry's type
  (`BodyL`). The census lists 87 lines for this slice in `inputs-and-pickers.baseline.txt`: 14 of `TextInput`, 8 of
  `SearchField`, 21 of `Select`, 13 of `Stepper`, 30 rungs of the field's ladder nothing reads and one of `FormInput`.
- The label is above the box and nowhere else, and the field keeps its focus in its own state and rebuilds on every
  focus (`_focused`), so a hover changes nothing and the first paint of the server can never show a focus.
- Nothing in the vocabulary can say that a field holds text, that a state changes a text's type, or that a border
  leaves a gap for a label that sits on it.

Material 3's field, read on 2026-12-26 in Compose's token files at version 41.1.19 and in its source, states eleven
parts across rest, hover, focus, error, error with hover, error with focus and disabled; a label that rests inside
the container in `BodyLarge` (16 on 24, 0.5) and rises to `BodySmall` (12 on 16, 0.4) while the field is focused or
holds text; a filled container with two round corners of 4dp and an indicator of 1dp that is 2dp under focus; and an
outlined one whose 1dp outline opens around the raised label, 4dp to each side of it. Fluent 2 puts the label above
or beside the control and draws its focus as a 2px line that grows under the field. Carbon, Polaris and Apple put it
above. Cura's design is a white field in a cream card, its label above in 16 over 22, bold, in the text colour.

## What Changes

- **A field is drawn by one component, `Field`**, which any control can be put in: the container, the indicator, the
  label, the placeholder, the prefix and the suffix, the leading and the trailing content, the supporting line and the
  counter. `TextInput` (and through it `NumberInput`, `MoneyInput`, `FormInput` and a date picker's field),
  `SearchField`, and the closed field of `Select` and `TimePicker` are a `Field` around their own content. An app
  writes `Field(child: …, title: "Tags")` around a control of its own.
- **Every part's look is the theme's.** `InputTheme` states a set of part looks, `FieldParts`, at rest, and the sets
  laid over it in error and read-only; hover, focus, disabled and populated are each part's own diffs. A search field
  and a picker's field are an `InputTheme` laid over the slot's (`InputTheme.Search`, `.Picker`).
- **The label sits where the language puts it.** `InputTheme.LabelPlacement` is `Above`, `Inside` or `Cutout`, and an
  instance says another through `style:`. Inside and cut out, the label rests where the text will be and rises while
  the field is focused or holds text, gliding between the two places and the two type styles.
- **A control's parts follow whether its entry holds text.** `BoxStyle.Populated` and `PartStyle.Populated`: a diff
  applied while the control around the box holds text in its entry, or says it is populated. No rebuild, and the
  server's first paint of a field with a value shows its label raised.
- **A state changes a text's type.** `StyleDiff.Type`, with `PartDiff.Role` and `.Type`, gliding on the geometry
  channel.
- **A border leaves a gap for a child that sits on it.** `Border.Cutout`, and the node `BorderCutout` around the
  child: the outlined field's notch, on both targets.
- **An entry takes its look from the part it is in**: its ink, its type and its caret's colour
  (`ContentStyle.Caret`, `PartStyle.Caret`). A field draws its own placeholder, as a part, and the entry still
  announces it. `TextInput` takes `lines`, `readOnly` and `counter`.
- **`TextInput` keeps no focus of its own.** It is a `Control`, and its focus, its hover and its press are the
  realizer's.
- **`PhotonTheme` states what the fields drew**, label above. **`MaterialTheme` states Material's filled field**, label
  inside, and `MaterialFields.Outlined`, label cut out, each from its token file.
- **The migration**, one line each: `Fill = c` is `Rest = new FieldParts { Container = new PartStyle { Background = c } }`;
  `BorderColor`, `BorderWidth` and `FocusBorderWidth` are the container's `Border` and its focus diff's;
  `Radius` is its `CornerRadius` or `Shape`; `DisabledFill` is its `Disabled.Background`; `LabelRole` is the label's
  `Role` or `Type`; `CaptionRole` and `CaptionGap` are the supporting line's `Role` and `InputTheme.SupportingGap`;
  `IconSize` is the leading part's `IconSize`; `SearchFill` and `SearchRadius` are in `Search`; `PickerPaddingX` and
  `PickerGap` are in `Picker`. `TextEntry(role: …)` is nullable. An app that states no input slot writes nothing.

What changes for an app on `MaterialTheme`, each towards Google's own: a field's label is inside its container, its
container is `SurfaceContainerHighest` with two round corners and an indicator, a hover and an error with a focus are
drawn, and a disabled field dims each part by its own opacity (0.04 for the container, 0.38 for the rest).

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `box-paint`: a border's gap for a child that sits on it.
- `text-entry`: several lines.
- `theme-slots`: the field's slot as parts, placements and kinds.
- `catalog-customization`: `Field`; the style requirement's scenarios in the new members; the name and the
  description unchanged by where the label is drawn.
- `catalog-look`: the family's baseline holds only kept entries.

## Impact

- **Public surface** (`eQuantic.UI.Primitives`): arrive `LabelPlacement`, `FieldParts`, `InputTheme.LabelPlacement`,
  `.LabelAlwaysRaised`, `.Rest`, `.Error`, `.ReadOnly`, `.Search`, `.Picker`, `.SupportingGap`, `.CutoutPadding`,
  `.UnlabelledPadding`, `BoxStyle.Populated`, `PartStyle.Populated`, `PartStyle.Caret`, `ContentStyle.Caret`,
  `StyleDiff.Type`, `PartDiff.Role`, `PartDiff.Type`, `Border.Cutout`, `BorderCutout`, `Control.Populated`,
  `TextEntry.DrawsPlaceholder`, `TextEntry.ReadOnly`, `IVisualNodeVisitor.Visit(BorderCutout, …)`. `*REMOVED*`:
  `InputTheme.PaddingX`, `.PickerPaddingX`, `.PickerGap`, `.BorderWidth`, `.FocusBorderWidth`, `.BorderColor`,
  `.Radius`, `.SearchRadius`, `.Fill`, `.DisabledFill`, `.SearchFill`, `.IconSize`, `.CaptionGap`, `.LabelRole`,
  `.CaptionRole`. `TextEntry`'s constructor widens and its `role` becomes nullable.
- **Public surface** (`eQuantic.UI.Components`): `Field` arrives with its factory; `TextInput` gains `lines`,
  `readOnly` and `counter`. (`eQuantic.UI.Material`): `MaterialFields`.
- **Realizers**: the web realizer and its TypeScript twin, Photon's layout, emit and semantics walks, the email walk
  (one more node, drawn as its child; no state).
- **The developer surface outside C#**: nothing.
- **Pins**: the variant matrix, the transpiled pins and the parity fixture move for the field family, by the lines
  `design.md` names, each read; `ThemeBridgeTests`' and `ThemeSlotsTests`' pins by the slot's new shape;
  `docs/design/tokens.json` gains the field's recipes.
- **Principles**: `docs/PRINCIPLES.md` section 3.10 (a slot is read at build; the vocabulary speaks no target's
  language), section 6 (Flutter first), the product principle (C# alone) and "no member survives to keep an old shape
  alive". It bends none.
