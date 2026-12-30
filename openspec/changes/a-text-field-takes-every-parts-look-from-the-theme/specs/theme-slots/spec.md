## ADDED Requirements

### Requirement: A field's slot states its parts, the sets laid over them, and its kinds

`InputTheme` SHALL state a field's look as `FieldParts`, a part look for each of the container, the indicator, the
label, the input, the placeholder, the prefix, the suffix, the leading and the trailing content, the supporting line
and the counter: `Rest`, and `Error` and `ReadOnly`, each laid over `Rest` member by member while the field is in
that condition. A part's hover, focus, press, disabled and populated looks SHALL be that part's own diffs.
`InputTheme.Search` and `InputTheme.Picker` SHALL each be an `InputTheme` laid over the slot's for a search field and
for a picker's closed field. `InputTheme` SHALL state no fill, border, radius, padding, icon size or type role of its
own beside its parts. Every member SHALL cross to the browser and merge as every slot member does.

#### Scenario: A label's colour under an error and a focus

- **WHEN** a theme's `Input` is
  `new InputTheme { Rest = new FieldParts { Label = new PartStyle { Foreground = muted, Focus = new PartDiff { Foreground = accent } } }, Error = new FieldParts { Label = new PartStyle { Foreground = danger, Focus = new PartDiff { Foreground = danger } } } }`
- **THEN** a field's label is `muted` at rest and `accent` focused, and with an error `danger` at rest and focused,
  on the web and on Photon

#### Scenario: A disabled field dims each part by its own look

- **WHEN** the container's part states `Disabled = new PartDiff { Background = ground.WithOpacity(0.04f) }` and the
  label's `Disabled = new PartDiff { Foreground = ink.WithOpacity(0.38f) }`
- **THEN** a disabled field draws each, and the theme's disabled opacity nowhere

#### Scenario: A search field of its own shape

- **WHEN** a theme states `Search = new InputTheme { Rest = new FieldParts { Container = new PartStyle { Shape = ShapeScale.Full } } }`
- **THEN** a `SearchField` is a pill and a `TextInput` keeps the slot's shape

#### Scenario: The slot crosses

- **WHEN** the server's theme states `Input.Rest.Label.Populated` with a type
- **THEN** the theme the browser builds answers the same type at `input.rest.label.populated`, and a field the
  browser renders again draws it

### Requirement: A field's label sits where its slot puts it

`InputTheme.LabelPlacement` SHALL be `Above`, `Inside` or `Cutout`, and a field's `style` SHALL say another. Above,
the label is drawn over the container. Inside and cut out, the label SHALL rest centred on the container's height
where the entry's text is, for a field of one line, and SHALL be raised while the field is focused or populated: to
the container's top padding inside, and centred on the container's top edge cut out, where the container's border
makes way for it. Raised, it SHALL be drawn in its `Populated` diff's type. It SHALL glide between the two places and
the two types under its transition, and nothing SHALL be built again. `InputTheme.LabelAlwaysRaised` SHALL keep it
raised at rest. A placeholder, a prefix and a suffix SHALL be hidden while a label rests where they are drawn.

#### Scenario: The three placements at rest and raised

- **WHEN** a field 56 high with a label of 16 on 24 at rest and 12 on 16 raised, and a top padding of 8, is drawn in
  each placement, empty and then holding text
- **THEN** above, the label's box is over the container in both; inside, its box is from 16 to 40 at rest and from 8
  to 24 raised; cut out, from 16 to 40 at rest and from -8 to 8 raised, on the web and on Photon

#### Scenario: A field with a value, before any script

- **WHEN** a field with its label inside is served holding "Ada" and the page's scripts are not run
- **THEN** the browser draws the label raised, and no frame shows it over the text

#### Scenario: A larger text

- **WHEN** the same field is drawn with the person's text size at 1.5
- **THEN** the resting label is still centred on the container's height on both targets

#### Scenario: Right to left

- **WHEN** the field is drawn right to left
- **THEN** the label, the gap and the leading content are at the right, mirrored

#### Scenario: A label longer than its field

- **WHEN** the label's words are wider than the field
- **THEN** it is one line ending in an ellipsis in both places, and the gap stops short of both corners

#### Scenario: A field with no label

- **WHEN** a field states no title
- **THEN** it draws no label and no gap, and its container takes `UnlabelledPadding`

### Requirement: Material's text fields are drawn from Material's tokens

`MaterialTheme` SHALL state its `Input` slot as Material 3's filled text field and `MaterialFields.Outlined` as its
outlined one, each value from the component's token file at the version the package names, and the distances the
token files do not state from Compose's Material 3.

#### Scenario: The filled field

- **WHEN** a `TextInput` with a title is drawn under `MaterialTheme`, at rest and focused
- **THEN** its container is `SurfaceContainerHighest`, at least 56 high, with corners of 4, 4, 0 and 0; its indicator
  is 1 high in `OnSurfaceVariant` and 2 high in `Primary` focused; its label rests inside in `BodyLarge` and
  `OnSurfaceVariant` and is raised in `BodySmall`, in `Primary` focused

#### Scenario: The outlined field

- **WHEN** the same field is drawn with `style: MaterialFields.Outlined`, empty and then holding text
- **THEN** it has no fill and an outline of 1 in `Outline` that takes no room; holding text, its label is centred on
  the top edge and the outline is not drawn from 4 before it to 4 after it

#### Scenario: An error with a focus

- **WHEN** the filled field has an error and the focus
- **THEN** its indicator, its label, its supporting line, its trailing content and its caret are `Error`, and its
  input is `OnSurface`

#### Scenario: A disabled field

- **WHEN** the filled field is disabled
- **THEN** its container is `OnSurface` at 0.04 and its label, its input, its indicator and its supporting line are
  `OnSurface` at 0.38

### Requirement: A field's parts keep the room they state, and its size's ladder reaches it whole

The padding of the label over the container, of the supporting line and of the count SHALL be drawn beside the gap the
slot states, and the container's `Width` and `Height` SHALL be the field's and its height in place of the ladder's.
`InputTheme.Controls.Container` and `CompactContainer` for the field's size SHALL be laid over its container, their type
over what the field writes (the input, the placeholder, the prefix and the suffix) and their icon size over its glyphs;
`Controls.PaddingX` SHALL be the container's side padding, `Controls.Gap` the gap between the row's parts and
`Controls.OutlineWidth` the width of the outline. Layer by layer, the SDK's recipes, the theme's slot and the instance's
style, a kind's record of each laid over its own, a layer's part and then its size SHALL beat both of a farther layer,
and a padding or a gap a layer's look states SHALL come before its ladder's. The theme's own ladder SHALL give a field its
height alone.

#### Scenario: A size that states a padding, a type and an icon size

- **WHEN** a theme's `Input.Controls.Container.Large` states a padding of 24, a type of 30 and an icon size of 32
- **THEN** a large field's container is padded 24, its value is written at 30 and its leading glyph is 32, on the web and
  on Photon

#### Scenario: An instance beside the theme's size

- **WHEN** the theme's large size states a padding of 24 and an instance's `Rest.Container` a padding of 6
- **THEN** the field is padded 6

#### Scenario: An instance that restates what the theme's size says

- **WHEN** the theme's ladder states a side padding and a gap for the large size, and an instance states those same two
  values in its own `Rest.Container.Padding` and `Gap` beside a ladder of its own that states others
- **THEN** the field takes the instance's two values and not its ladder's

#### Scenario: A search field's clear button

- **WHEN** a theme's `Input.Controls.Container.Medium` states a height of 52 and an instance's `Rest.Trailing` an icon
  size of 18
- **THEN** the clear button is 52 high and its glyph 18

#### Scenario: An instance's sides where the theme states a case

- **WHEN** a theme states a padding for a field with no label, one for several lines and an inset for its icons, and an
  instance states a side padding of 30 for its container
- **THEN** the field's sides are 30 with a label, with none, over several lines and beside an icon, and its several lines
  keep the top and the bottom the theme states for them

#### Scenario: Material's icons

- **WHEN** a field under `MaterialTheme`, filled or outlined, has a leading and a trailing icon
- **THEN** each icon is 12 from the container's edge and 16 from the text, an end with no icon keeps its 16, and an
  outlined field's label rises to 16 from the start

#### Scenario: Material's room around the label and the supporting line

- **WHEN** a theme states `Label.Padding` of 4 at each side and `Supporting.Padding` of 16 at each side and 4 above
- **THEN** the label over the container starts 4 in, and the supporting line 16 in and 4 further below the container

## MODIFIED Requirements

### Requirement: The SDK's themes fill the form control slots

`PhotonTheme` SHALL answer the five form control slots with the values its components drew before the slots existed, so that every pinned output stays byte for byte, apart from what a change that restates a slot names as moved. `MaterialTheme` SHALL answer them from Material 3's component specifications.

#### Scenario: Photon draws what it drew

- **WHEN** the transpiled pins, the parity fixture and the realizers' goldens are produced under `PhotonTheme`
- **THEN** they are byte for byte what they were before the slots, apart from the lines a restated slot's change names

#### Scenario: Material draws its own text field

- **WHEN** a `TextInput` is lowered under `MaterialTheme`
- **THEN** its container is at least 56dp tall with an indicator of 1dp, and 2dp while focused
