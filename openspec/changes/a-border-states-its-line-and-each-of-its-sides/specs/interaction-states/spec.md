## RENAMED Requirements

- FROM: `### Requirement: A state's border follows the edges its box draws`
- TO: `### Requirement: A state's border is drawn in place of the box's`

## MODIFIED Requirements

### Requirement: A hover applies every member of its diff on every target

While a box is hovered, every member its `Hover` diff sets SHALL apply, on the web and on Photon:
background, border, elevation, opacity, gradient, backdrop blur, transform and
custom shadows. A member the diff leaves unset SHALL keep the base value.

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
web as on Photon, in the room the box's resting border keeps. A diff that sets none SHALL keep the box's.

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

### Requirement: A collapsed look interpolates or is refused

`BoxStyle.Collapsed` SHALL refuse, where it is written, a diff that sets `Gradient`, or a `Border` whose widths,
lines, alignment or overlay differ from the box's own, naming the member: a gradient does not interpolate, and of a
border only the colours blend. A collapsed border of the box's own shape SHALL blend each side's colour.

#### Scenario: A gradient in a collapsed look

- **WHEN** a `BoxStyle` is written with `Collapsed = new StyleDiff { Gradient = … }`
- **THEN** the construction throws an `ArgumentException` naming `Gradient`

#### Scenario: A wider border in a collapsed look

- **WHEN** a `BoxStyle` is written with `Border = new Border(1, c)` and
  `Collapsed = new StyleDiff { Border = new Border(2, c) }`, in either order
- **THEN** the construction throws an `ArgumentException` naming `Border`

#### Scenario: A border that fades in

- **WHEN** a box with `Border = Border.Only(BorderSides.Bottom, 1, transparent)` and
  `Collapsed = new StyleDiff { Border = Border.Only(BorderSides.Bottom, 1, line) }` is in a header half collapsed
- **THEN** both targets draw its bottom side at half of `line`'s alpha
