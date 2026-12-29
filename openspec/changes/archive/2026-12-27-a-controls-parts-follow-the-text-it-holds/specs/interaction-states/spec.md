## ADDED Requirements

### Requirement: A control's parts follow whether its entry holds text

A box SHALL apply its `Populated` diff while the control it is inside is populated. A control SHALL be populated
while a `TextEntry` it holds, and no control nested in it holds, has text, or as its `Control` states: a `Control`
whose `Populated` is true is populated whatever it holds, and one whose `Populated` is false is not. On the web the
diff SHALL be a rule selecting on the control's host, with no handler and the same markup before and after hydration,
so a field the server wrote with a value is drawn populated before any script runs. On Photon it SHALL follow the
entry's text from one frame to the next, with nothing built again. A disabled control SHALL still show it.

#### Scenario: A label that follows what its field holds

- **WHEN** a `Control` holds a box with `Populated = new StyleDiff { Foreground = accent }` over a `Text`, beside a
  `TextEntry("")`, and a person types one character
- **THEN** both targets draw the text in `accent`, and nothing is built again

#### Scenario: A field the server wrote with a value

- **WHEN** the same field is served with `TextEntry("Ada")` and the page's scripts are not run
- **THEN** the browser draws the text in `accent`

#### Scenario: A control that says it is populated

- **WHEN** a `Control(child, populated: true)` holds the box and no entry
- **THEN** both targets draw the text in `accent`, and with `populated: false` around an entry that holds text
  neither does

#### Scenario: An entry in a control of its own

- **WHEN** a `Control` holds the box and, nested in it, a `Control` around a `TextEntry("Ada")`
- **THEN** neither target draws the outer box's text in `accent`

#### Scenario: A disabled field with a value

- **WHEN** the field is `Control(child, disabled: true)` and its entry holds text
- **THEN** both targets draw the text in `accent`, and no hover, focus or press of it

### Requirement: A populated diff lies under a control's hover, focus and press

When more than one diff applies to a box, they SHALL be laid member by member in this order, the later over the
earlier, on both targets: the box's own style, its scrolled diff, its collapsed look, its `Populated` diff, its
`Hover` diff, its `Focus` diff, its `Pressed` diff. The elevation and the shadows are one member of the collapsed look:
where a diff over it sets either, the box SHALL be drawn with that one and its own other one, and not with the blend's.

#### Scenario: A populated and focused box

- **WHEN** a box declares `Populated` and `Focus` diffs that each set `Foreground`, and its control is populated and
  focused
- **THEN** the box's text is drawn in the focus diff's colour on both targets

#### Scenario: A populated box that raises its shadow under a collapsing header

- **WHEN** a box with an elevation of 1 and a shadow of its own declares a `Collapsed` diff that changes both and
  `Populated = new StyleDiff { Elevation = 3 }`, its control is populated and its header is half collapsed
- **THEN** both targets draw the elevation of 3 and the box's own shadow

#### Scenario: A populated box under a scrolled header

- **WHEN** a box inside a scrolled `Pinned` declares `Scrolled` and `Populated` diffs that each set `Opacity`, and its
  control is populated
- **THEN** the box shows the populated diff's opacity on both targets

### Requirement: A state changes the type of the text its box hands down

`StyleDiff.Type` SHALL replace, while its state is active, the type the box hands down to the text and the entry
inside it that state none of their own, on the web and on Photon. It SHALL glide on the geometry channel under the
box's transition: the size, the line height and the tracking interpolate, and the text is set at each frame in the
interpolated style. Under less motion it SHALL be drawn at once.

A state's type that names neither a family nor the code face SHALL leave the face as it is under that state, and one that
is not italic the slant: the one of a state under it that is active too, else the box's.

#### Scenario: A label that shrinks under focus

- **WHEN** a box hands down a type of 16 on 24 and declares `Focus = new StyleDiff { Type = new TypeStyle(12f, 16f, FontWeight.Regular) }`,
  and its control takes the focus
- **THEN** the text's line box is 16 high and its glyphs are set at 12 on both targets, within a device pixel of each
  other

#### Scenario: The glide

- **WHEN** the box's transition names `StyleChannels.Size` and the focus arrives
- **THEN** halfway through the transition's time on a linear curve the text is set at 14 on a line of 20, on both
  targets

#### Scenario: A text that states its own type

- **WHEN** the text inside the box is `Text("x", TypeRole.Caption)`
- **THEN** the state does not change it

#### Scenario: Two states, one that names a face

- **WHEN** a box's `Populated` type names a family and is italic, its `Focus` type names neither, and its control holds text
  and the focus
- **THEN** the text is set at the focus's size in the populated type's family, italic, on both targets

## MODIFIED Requirements

### Requirement: A pinned header's scrolled style applies every member on every target

While the surface a `Pinned` header pins to has scrolled past `Pinned.ScrolledThreshold` (8dp), every
member of its `ScrolledStyle` SHALL apply, on the web and on Photon, under the header's own `Transition`.
Its `Border` is the whole border it states, a hairline along the bottom edge as
`Border.Only(BorderSides.Bottom, 1, line)`, and the header draws none when it states none. The surface SHALL be
the nearest ScrollView around the header, or the page when there is none.

A header hands no type down, so a `ScrolledStyle` that sets `Type` SHALL be refused: a box inside the header sets it in its
own `Scrolled` look.

#### Scenario: The member a developer reaches for first

- **WHEN** a header's `ScrolledStyle` sets `Elevation = 2`, and the page scrolls past 8px
- **THEN** the web writes the elevation's shadow under the header's `[data-eq-scrolled]` rule, and
  Photon draws it while the scroll view is past 8dp

#### Scenario: A header in a scrolling panel

- **WHEN** a header pinned inside a ScrollView panel is on a page that scrolls, and only the page has
  scrolled
- **THEN** the header is not scrolled; when the panel scrolls past the threshold, it is

#### Scenario: The threshold

- **WHEN** the surface is at 8 and then at 9
- **THEN** the header is not scrolled at 8 and is at 9, on both targets

#### Scenario: A type no text would take

- **WHEN** a header is built with `ScrolledStyle = new StyleDiff { Type = type }`
- **THEN** building it throws, naming the box's `Scrolled` look, on both targets
