## RENAMED Requirements

- FROM: `### Requirement: A state's border follows the edges its box draws`
- TO: `### Requirement: A state's border is drawn in place of the box's`

## MODIFIED Requirements

### Requirement: A pinned header's scrolled style applies every member on every target

While the surface a `Pinned` header pins to has scrolled past `Pinned.ScrolledThreshold` (8dp), every
member of its `ScrolledStyle` SHALL apply, on the web and on Photon, under the header's own `Transition`.
Its `Border` is the whole border it states, a hairline along the bottom edge as
`Border.Only(BorderSides.Bottom, 1, line)`, and the header draws none when it states none. The surface SHALL be
the nearest ScrollView around the header, or the page when there is none.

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

### Requirement: A hover applies every member of its diff on every target

While a box is hovered, every member its `Hover` diff sets SHALL apply, on the web and on Photon:
background, border, elevation, opacity, backdrop blur, transform and custom
shadows. A member the diff leaves unset SHALL keep the base value.

#### Scenario: A hover that lifts a box

- **WHEN** a box declares `Hover = new StyleDiff { Transform = Transform2D.Translate(0, -2) }` and the
  pointer is over it
- **THEN** the web writes `transform: translate(0, -2px)` under the box's `:hover` class, and Photon
  draws the box translated two units up

#### Scenario: A hover that raises the elevation, on Photon

- **WHEN** a box at elevation 1 declares `Hover = new StyleDiff { Elevation = 3 }` and is hovered
- **THEN** Photon draws elevation 3's shadow, where it drew elevation 1's

### Requirement: A state's border is drawn in place of the box's

While a state is active, the `Border` its diff sets SHALL be drawn in place of the box's, every side of it, on the
web as on Photon, in the room the box's resting border keeps. A diff that sets none SHALL keep the box's. The border
drawn, and the place of the content, SHALL be the same whichever state under it is active too, whether either border is
drawn inside, on or outside the edge, or draws nothing.

#### Scenario: A hover that recolours one side's neighbours

- **WHEN** a box with `Border = new Border(stroke, stroke, stroke, accessible)` declares
  `Hover = new StyleDiff { Border = new Border(strokeHover, strokeHover, strokeHover, accessibleHover) }`
- **THEN** under the pointer both targets draw three sides in `strokeHover` and the bottom in `accessibleHover`

#### Scenario: A hover border on a box that draws one edge

- **WHEN** a box with `Border = Border.Only(BorderSides.Bottom, 1, c)` declares
  `Hover = new StyleDiff { Border = Border.Only(BorderSides.Bottom, 2, c) }`
- **THEN** the web's hover rule widens the bottom side alone, never a shorthand that draws four edges, and the
  box's content does not move

#### Scenario: A focus that thickens an overlaid outline

- **WHEN** a box with `Border = new Border(1, outline) { Overlay = true }` declares
  `Focus = new StyleDiff { Border = new Border(3, primary) { Overlay = true } }` and its control takes focus
- **THEN** both targets draw 3 units of `primary` inside its edge, and its content does not move

#### Scenario: A border inside the edge over a state's that is laid over it

- **WHEN** a box with `Populated = new StyleDiff { Border = new Border(2, a) { Overlay = true } }` and
  `Focus = new StyleDiff { Border = new Border(2, b) }` is populated, and its control takes focus
- **THEN** both targets draw 2 units of `b` and nothing of `a`

#### Scenario: A focus ring on a box with no room, under a press that raises it

- **WHEN** a box with neither padding nor border declares `Focus = new StyleDiff { Border = new Border(2, ring) }`
  and `Pressed = new StyleDiff { Elevation = 2 }`, and its control is focused and held down
- **THEN** both targets draw the ring inside the box's edge and the raised shadow

#### Scenario: A box inside a box, each drawing a state's border with no room

- **WHEN** the pointer is over an outer box and not over the box inside it, and both declare a hover border their
  padding cannot hold
- **THEN** the outer box draws its border and the inner one draws none

### Requirement: A collapsed look interpolates or is refused

`BoxStyle.Collapsed` SHALL refuse, where it is written, a diff whose `Background` is not one plain colour (a solid
brush laid and clipped at the border box), or a `Border` whose widths, lines, alignment or overlay differ from the
box's own, naming the member: only a colour blends between two looks, where a fill is laid or clipped does not, and of
a border only the colours blend. The box's `Border` and its `Collapsed` SHALL be checked against each other by
whichever is written second. A collapsed border of the box's own shape SHALL blend each side's colour.

#### Scenario: A gradient in a collapsed look

- **WHEN** a `BoxStyle` is written with `Collapsed = new StyleDiff { Background = Brush.Linear(…) }`
- **THEN** the construction throws an `ArgumentException` naming `Background`

#### Scenario: A colour clipped to the padding box in a collapsed look

- **WHEN** a `BoxStyle` is written with `Collapsed = new StyleDiff { Background = new SolidBrush(theme.Surface) {
  ClipTo = BoxArea.Padding } }`
- **THEN** the construction throws an `ArgumentException` naming `Background`

#### Scenario: A colour in a collapsed look

- **WHEN** a `BoxStyle` is written with `Collapsed = new StyleDiff { Background = theme.Surface }`
- **THEN** it is built, and the fill blends toward that colour as the header collapses

#### Scenario: A wider border in a collapsed look

- **WHEN** a `BoxStyle` is written with `Border = new Border(1, c)` and
  `Collapsed = new StyleDiff { Border = new Border(2, c) }`, in either order
- **THEN** the construction throws an `ArgumentException` naming `Border`

#### Scenario: A border that fades in

- **WHEN** a box with `Border = Border.Only(BorderSides.Bottom, 1, transparent)` and
  `Collapsed = new StyleDiff { Border = Border.Only(BorderSides.Bottom, 1, line) }` is in a header half collapsed
- **THEN** both targets draw its bottom side at half of `line`'s alpha

### Requirement: A control's focus shows on every box inside it

While a `Pressable` has keyboard focus, every box inside it that declares a `Focus` diff SHALL apply
it, on the web and on Photon, up to a control nested in it, whose boxes SHALL apply their `Focus` diff
only while that control is the one focused.

#### Scenario: A focused control

- **WHEN** a `Pressable` over a box with `Focus = new StyleDiff { Border = new Border(2, theme.FocusRing) }`
  takes keyboard focus
- **THEN** the web writes the border under the focus family's selector for the box's class, and
  Photon draws the box with that border

#### Scenario: A row focused around a control

- **WHEN** a pressable row holding a pressable control takes keyboard focus
- **THEN** both targets draw the row's box focused and the control's box unfocused, the web through a
  focus family that leaves out a box under a control inside the focused one
