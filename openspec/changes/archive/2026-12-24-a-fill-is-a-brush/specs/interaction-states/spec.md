## MODIFIED Requirements

### Requirement: A hover applies every member of its diff on every target

While a box is hovered, every member its `Hover` diff sets SHALL apply, on the web and on Photon:
background, border colour and width, elevation, opacity, backdrop blur, transform and
custom shadows. A member the diff leaves unset SHALL keep the base value.

#### Scenario: A hover that lifts a box

- **WHEN** a box declares `Hover = new StyleDiff { Transform = Transform2D.Translate(0, -2) }` and the
  pointer is over it
- **THEN** the web writes `transform: translate(0, -2px)` under the box's `:hover` class, and Photon
  draws the box translated two units up

#### Scenario: A hover that raises the elevation, on Photon

- **WHEN** a box at elevation 1 declares `Hover = new StyleDiff { Elevation = 3 }` and is hovered
- **THEN** Photon draws elevation 3's shadow, where it drew elevation 1's

### Requirement: A state's background layers compose the way the base's do

While a state sets `Background`, the box's fill SHALL be the state's brush and nothing of the base's, on both
targets. The web SHALL write, under the state, `background-color` and every background list the state's brush
has, one entry per layer as the base writes them. A state's brush with no image layer SHALL write
`background-image: none` when the box's fill at rest, or another of its states', has an image layer, and SHALL write
no `background-image` when none has, so that a box whose fills are all solids writes none; a clip is written and
replaced the same way. A fill that changes from a solid to a solid SHALL glide when the box's transition covers
colours, as it did, and any other change of fill SHALL apply at once on both targets, with one limit on the web: CSS
takes a transition from the style arrived at, so a box that can show a fill that is not a `SolidBrush` (a gradient,
a pattern or layers, layers of solids alone included), at rest or in a state, SHALL apply every change of fill at once there, a solid to a solid included, and a re-render from such a fill
to a solid, which the new style alone decides, still fades the colour under it on the web.

#### Scenario: A hover gradient over a patterned box

- **WHEN** a box whose fill is a grid over a colour declares `Hover = new StyleDiff { Background =
  Brush.Layered(colour, grid, sheen) }`, `sheen` a linear gradient
- **THEN** the web's `:hover` writes the gradient and the grid as `background-image`, and `auto` and the grid's
  size as `background-size`

#### Scenario: A hover of one colour over a gradient

- **WHEN** a box whose fill is a gradient declares `Hover = new StyleDiff { Background = theme.Surface }` and is
  hovered
- **THEN** the web's `:hover` writes the colour and `background-image: none`, Photon draws the colour alone, and
  neither draws the gradient

#### Scenario: A box of solids alone

- **WHEN** a box filled with a colour declares a hover, a focus and a press of other colours
- **THEN** the web writes each state's `background-color` and no `background-image`

#### Scenario: An image in one state, cleared by another

- **WHEN** a box filled with a colour declares a hover of a gradient and a press of a colour
- **THEN** the press writes `background-image: none`, so the pressed box shows the colour alone while the pointer is
  over it

#### Scenario: A box that can show a gradient

- **WHEN** a box with `Transition` over colours, filled with a colour, declares a hover of another colour and a press
  of a gradient
- **THEN** the web leaves `background-color` out of its transition, so the hover applies at once, where Photon
  glides it

#### Scenario: A gradient that becomes another

- **WHEN** a box with `Transition` over colours hovers from one gradient to another
- **THEN** both targets draw the second from the first frame of the hover

### Requirement: A collapsed look interpolates or is refused

`BoxStyle.Collapsed` SHALL refuse, where it is written, a diff whose `Background` is not one plain colour (a solid
brush laid and clipped at the border box) or that sets `BorderWidth`, naming the member: only a colour blends between
two looks, where a fill is laid or clipped does not, and a border width moves layout.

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
