## REMOVED Requirements

### Requirement: A box paints a list of patterns from a closed set that every realizer draws

**Reason**: `BoxStyle.Patterns`, `IPatternVisitor` and the fixed order of a box's four fill members go. The three
patterns are kinds of `Brush`, drawn through `IBrushVisitor`, and their order is the order a layered brush is written
in ("A box's fill is a brush from a closed set that every realizer draws" and "Layers paint in the order they are
written", below).

**Migration**: `Patterns = [p]` is `Background = p`, and a fill of several members is `Background =
Brush.Layered(colour, patterns…, glow, gradient)`, the order they were painted in.

## ADDED Requirements

### Requirement: A box's fill is a brush from a closed set that every realizer draws

`BoxStyle.Background`, `StyleDiff.Background` and `FlexNode.Background` SHALL take a `Brush`, whose kinds are
`SolidBrush`, `LinearGradient`, `RadialGradient`, `ConicGradient`, `GridPattern`, `DrawingPattern`, `ImagePattern`
and `LayeredBrush`, and no other. A type outside the vocabulary's assembly SHALL NOT be able to derive from `Brush`,
`Gradient`, `Pattern` or `ArtworkPattern`. A `ColorToken` and a `ColorToken?` SHALL convert to a brush implicitly, a
null token to no brush, and a box with no brush SHALL paint no fill.

Every realizer SHALL draw a brush through `IBrushVisitor<TState, TResult>`, which has one method per kind, so adding
a kind is a build error in every realizer that does not draw it. The runtime's twin SHALL dispatch on `brushKind`
with an exhaustive check, so adding a kind fails its type check too. `BoxStyle` SHALL have no `Gradient`, `Glow` or
`Patterns` member, and `StyleDiff` no `Gradient`.

Every brush SHALL answer the colours it paints with, in a stated order (`Colors`), and the same brush painted in
others (`WithColors`). `WithOpacity` SHALL scale the alpha of each of them and multiply a vector tile's own opacity,
and SHALL leave a raster tile as it is.

#### Scenario: A colour is written as before

- **WHEN** a box sets `Background = theme.Surface`
- **THEN** it compiles, the web writes the same `background-color` as before, Photon emits the same fill as before,
  and the component's transpiled module is byte for byte what it was

#### Scenario: A grid draws as it did

- **WHEN** a box with no border and square corners sets `Background = new GridPattern(56, Theme.Border)`
- **THEN** the web writes the same two hairline layers and `56px 56px, 56px 56px` as `Patterns = [grid]` wrote, and
  Photon emits the same hairline fills

#### Scenario: A kind a realizer does not draw

- **WHEN** a ninth kind is added to `Brush` and `IBrushVisitor` gains its method
- **THEN** the web realizer, Photon's emitter, the email realizer and the runtime's twin each fail to build until
  they draw it

#### Scenario: A row's own fill

- **WHEN** a `Row` sets `Background = Brush.Linear(GradientDirection.ToBottom, a, b)`
- **THEN** both targets draw the gradient behind the row's children, inside its corner radius

#### Scenario: A brush at half opacity

- **WHEN** `Brush.Layered(red, Brush.Linear(GradientDirection.ToRight, blue, white), linen).WithOpacity(0.5f)` is
  built, `linen` being an `ImagePattern`
- **THEN** its colours are red, blue and white at half their alpha, in that order, and the raster tile is the one
  it was

### Requirement: Layers paint in the order they are written

`Brush.Layered` SHALL paint its brushes in the order given, the last on top, on both targets. A layered brush given
as a layer SHALL be flattened into the list where it is built, and an empty list or a null layer SHALL be refused
with an exception naming the parameter. The web SHALL write a solid that is the bottom layer as `background-color`,
and a solid anywhere else as an image layer of that one colour.

#### Scenario: A colour, a grid, a spotlight and a sheen

- **WHEN** a box sets `Background = Brush.Layered(surface, grid, glow, sheen)`, a radial and a linear gradient over a
  grid over a colour
- **THEN** the web's `background-image` lists the sheen, the glow, then the grid's two layers, over
  `background-color`, and Photon draws the colour, the grid, the glow, then the sheen: what `Background`,
  `Patterns`, `Glow` and `Gradient` drew together before

#### Scenario: A colour over a gradient

- **WHEN** a box sets `Brush.Layered(Brush.Linear(GradientDirection.ToRight, black, white), red at half alpha)`
- **THEN** both targets read (128, 0, 0) at the box's start and (255, 127, 127) at its end, within 2, as Chromium
  159 reads the two layers

#### Scenario: Layers inside layers

- **WHEN** `Brush.Layered(a, Brush.Layered(b, c))` is built
- **THEN** it equals `Brush.Layered(a, b, c)`

### Requirement: A gradient takes any number of stops, resolved as CSS resolves them

A gradient SHALL take one or more `GradientStop`s, each a `ColorToken` with an optional offset, and a `ColorToken`
SHALL convert to a stop. `Gradient.Resolved` SHALL be the list every target draws: the first stop without an offset
at 0 and the last at 1; an offset below an earlier one raised to the largest earlier one; and each run of stops
without offsets spaced evenly between its neighbours. An offset MAY lie outside 0 to 1. Two stops at one offset SHALL
be a hard step. Before the first stop the colour SHALL be the first stop's, and after the last the last's. A stop's
`Midpoint`, 0.5 by default, SHALL be the fraction of the span from the stop before it at which the mix is half-way,
with the weight CSS Images 4 gives a transition hint. Two gradients of one kind SHALL be equal when their members
and their stops are, in order.

The construction SHALL refuse, with an `ArgumentOutOfRangeException` naming its parameter: no stops; an offset that
is not finite or lies past a million either way; a midpoint that is not above 0 and below 1.

#### Scenario: Five stops on an angle

- **WHEN** a 400 by 240 box sets `Brush.Linear(GradientLine.Angle(30), red, new GradientStop(yellow, 0.2f),
  new GradientStop(lime, 0.5f), new GradientStop(blue, 0.8f), black)`
- **THEN** both targets read (255, 2, 0) at its bottom-left corner, (0, 255, 0) at its centre, (249, 255, 0) at
  (100, 200) and (0, 7, 248) at (300, 40), within 2, as Chromium 159 reads them, on the Reference backend, Metal
  and Vulkan

#### Scenario: Three colours with no offsets

- **WHEN** a gradient is built from three colours
- **THEN** its resolved offsets are 0, 0.5 and 1

#### Scenario: An offset below an earlier one

- **WHEN** a gradient is built with offsets 0.8, 0, none and 1
- **THEN** its resolved offsets are 0.8, 0.8, 0.9 and 1, as CSS Images 4's own example resolves

#### Scenario: A hard step

- **WHEN** a gradient toward the right holds red at 0 and 0.5 and blue at 0.5 and 1 on a 400 dp wide box
- **THEN** the pixel before the middle is red and the pixel at it blue, on both targets

#### Scenario: A midpoint

- **WHEN** a gradient toward the right runs from red to blue with the blue stop's `Midpoint` at 0.2
- **THEN** both targets read (126, 0, 128) a fifth of the way along and (65, 0, 189) at the middle, within 2, as
  Chromium 159 reads `linear-gradient(to right, #f00, 20%, #00f)`

#### Scenario: Refusals

- **WHEN** a gradient is built with no stops, or with a stop whose `Midpoint` is 1
- **THEN** the construction throws `ArgumentOutOfRangeException` naming `stops`

### Requirement: A linear gradient runs along an angle, toward a side or corner, or between two points

A `LinearGradient`'s `GradientLine` SHALL be one of three forms, drawn alike on both targets:

- an angle in degrees clockwise from toward the top, on the line CSS places for it: through the box's centre, of
  length `abs(W × sin A) + abs(H × cos A)`;
- a `GradientDirection`, which converts to a line: toward a side, or toward a corner on the line "A corner's gradient
  line is CSS's on both targets" requires. `GradientDirection` SHALL hold the four sides and the four corners;
- two points given as fractions of the box, offset 0 at the first and 1 at the second, the colour constant along
  every line perpendicular, in dp, to the line between them.

On the web an angle and a direction SHALL be written as CSS writes them. Two points on one axis SHALL be written as
a gradient toward that side with its offsets rescaled, and two points on a diagonal as an image whose gradient
resolves its points against the box, its stops the gradient's `Sampled` list.

#### Scenario: Between two corners is not toward a corner

- **WHEN** a 400 by 240 box's gradient runs from black to white, once toward the bottom right and once between
  `(0, 0)` and `(1, 1)`
- **THEN** the first reads 128 at the top-right corner and the second 188, and the second reads 68 at the bottom-left
  corner, 0 at the top-left and 254 at the bottom-right, within 2, on both targets, as Chromium 159 reads them

#### Scenario: A tall box

- **WHEN** a 240 by 400 box's gradient runs from black to white between `(0, 0)` and `(1, 1)`
- **THEN** both targets read 68 at the top-right corner and 187 at the bottom-left, within 2

#### Scenario: Two points along one axis

- **WHEN** a gradient runs between `(0.25, 0.5)` and `(0.75, 0.5)` from red to blue
- **THEN** the web writes `linear-gradient(to right, … 25%, … 75%)` and no image

### Requirement: A radial gradient is centred and sized as CSS sizes one

A `RadialGradient` SHALL take a centre as fractions of the box, the middle by default, and a `RadialExtent`, the
farthest corner by default. `RadialExtent` SHALL hold, beside the ellipse of each of its four sizes, the circle of
each: one radius, the distance from the centre to that side or corner. A stop's offset SHALL be the fraction of the
radius, 0 at the centre. One computation SHALL size the ellipse for a brush and for an opacity mask.

#### Scenario: A circle to the closest side

- **WHEN** a 400 by 240 box's gradient runs from black to white along the circle of the closest side, centred at
  `(0.25, 0.5)`
- **THEN** its radius is 100 dp, and both targets read 128 at 50 dp from the centre, to its right and below it, and
  254 at 100 dp, within 2, as Chromium 159 reads `radial-gradient(circle closest-side at 25% 50%, #000, #fff)`

#### Scenario: The defaults

- **WHEN** a 400 by 240 box sets `Brush.Radial(black, white)` with no centre and no extent
- **THEN** both targets read 180 at the middle of its right edge and 179 at the middle of its top edge, within 2, as
  Chromium 159 reads `radial-gradient(#000, #fff)`

#### Scenario: A spotlight in dp

- **WHEN** a box sets `Brush.Radial(new Point(0.5f, 0), RadialExtent.Dp(400, 300), glow, transparent)`
- **THEN** both targets draw what `Glow = new RadialGradient(glow, transparent, 0.5f, 0, 400, 300)` drew

### Requirement: A conic gradient turns round a point

A `ConicGradient` SHALL take a centre as fractions of the box, the middle by default, and an angle in degrees
clockwise from toward the top where its turn starts, 0 by default. A stop's offset SHALL be the fraction of one
clockwise turn from there.

#### Scenario: A turn that starts toward the right

- **WHEN** a 200 by 200 box sets `Brush.Conic(new Point(0.5f, 0.5f), 90, red, blue)`
- **THEN** both targets read (191, 0, 63) below the centre, (128, 0, 127) to its left and (63, 0, 191) above it, within
  2, as Chromium 159 reads `conic-gradient(from 90deg, #f00, #00f)`, on the Reference backend, Metal and Vulkan

### Requirement: Past its stops a gradient holds, repeats, mirrors or stops

`Gradient.Spread` SHALL be `Clamp` by default: the first stop's colour before it and the last's after it. `Repeat`
SHALL repeat the stops in both directions, shifted by multiples of the distance from the first to the last.
`Mirror` SHALL repeat them alternately forward and backward. `Decal` SHALL paint nothing before the first stop or
after the last. The web SHALL write `Repeat` as the gradient's repeating form, `Mirror` as the repeating form of the
stops followed by their reverse, and `Decal` as a transparent stop at each end.

#### Scenario: A repeat

- **WHEN** a 200 dp wide gradient toward the right runs from black at 0 to white at 0.25 with `Spread =
  GradientSpread.Repeat`
- **THEN** both targets read 2 at x = 0, 253 at 49, 2 at 50 and 130 at 75, within 2

#### Scenario: A mirror

- **WHEN** a 400 dp wide gradient toward the right runs from black at 0 to white at 0.25 with `Spread =
  GradientSpread.Mirror`
- **THEN** both targets read 1 at x = 0, 254 at 99, 126 at 150, 1 at 200 and 128 at 250, within 2

#### Scenario: A decal

- **WHEN** a 400 dp wide gradient toward the right over white runs from red at 0.25 to blue at 0.75 with `Spread =
  GradientSpread.Decal`
- **THEN** both targets read white at x = 50 and at 300, and (254, 0, 0) at 100, within 2

### Requirement: Every brush is laid in one area of the box and stops at another

Every brush SHALL have an `Area`, where it is laid, and a `ClipTo`, where it stops, each one of the border, padding
and content areas a pattern is placed in. `ClipTo` SHALL be the border area by default for every kind, so a fill
runs to the box's edge under its border, and `BoxArea.Padding` SHALL stop it at the border's inner edge, inside the
corner radii of that area. `Area` SHALL be the border area by default for a solid and a gradient, the gradient's
line and centre measured on it, and the padding area by default for a pattern, as before. The web SHALL write each
layer's origin and clip, and a gradient layer's origin as the border box when its box draws a border.

#### Scenario: A gradient under a translucent border

- **WHEN** a 200 dp wide box with a transparent 20 dp border sets a gradient toward the right from black to white
- **THEN** both targets read 7 at x = 5 and 250 at x = 195, within 2, where the web read 232 and 25 with the
  gradient starting again under the border

#### Scenario: A fill that stops at the border's inner edge

- **WHEN** a box over a white page with a 4 dp border of black at half alpha sets `Background = Brush.Solid(red) with
  { ClipTo = BoxArea.Padding }`
- **THEN** on both targets a pixel under the border is (128, 128, 128), the border over the page, and with the
  default `ClipTo` it is (128, 0, 0), the border over the fill, within 2

#### Scenario: A grid keeps its areas

- **WHEN** a 200 by 120 box with a 4 dp border and a corner radius of 16 sets a 50 dp grid as its `Background`
- **THEN** its rules are where "Every pattern is placed in one area of the box and clipped to another" puts them:
  the vertical ones at x = 4, 54, 104 and 154

### Requirement: Photon draws a gradient's stops from one table, alike on every backend

`Gradient.ColorAt` SHALL be the normative colour at a position along a gradient, from its resolved stops, their
midpoints, its interpolation and its spread. `Gradient.Sampled` SHALL be the stops a target that mixes premultiplied
in sRGB draws: the resolved stops when the gradient mixes in sRGB with every midpoint at a half, and otherwise
stops such that the mix between neighbours is within half a level of 255 of `ColorAt` at every position.

Photon SHALL draw a gradient of any number of stops from a stop table: a data texture every backend reads texel by
texel, never through a sampler, finding a position's stop by a binary search. A list longer than the texture any
device holds SHALL be resampled, never refused. A gradient of two stops that mixes in sRGB with `Clamp` SHALL be
drawn from the draw's own uniforms, as before. A text's gradient SHALL be drawn from the same table. The Reference
backend, Metal and Vulkan SHALL draw alike.

#### Scenario: Two stops are drawn as they were

- **WHEN** every golden scene of the engine is drawn after the change
- **THEN** each matches its golden as it did before, on the Reference backend, Metal and Vulkan

#### Scenario: A thousand stops

- **WHEN** a gradient of a thousand alternating black and white hard steps is drawn across a 2000 px box
- **THEN** every backend draws a thousand bands with an edge of one pixel, in one fill

#### Scenario: A third stop on Photon

- **WHEN** #2527's suite asks Photon about a gradient's third stop
- **THEN** Photon draws it, and the baseline holds no line for a gradient's stops

## MODIFIED Requirements

### Requirement: A gradient's stops mix as the web draws them

A brush's gradient of any kind and a text's gradient SHALL mix their stops premultiplied on Photon, as a CSS
gradient does: each colour weighed by its alpha, and the mix divided by the mixed alpha. The mix SHALL be made in
the gradient's `Interpolation`: gamma-encoded sRGB by default, or `SrgbLinear`, `Oklab`, `Oklch`, `Lab`, `Lch`,
`Hsl` or `Hwb`, the hue of `Oklch`, `Lch`, `Hsl` and `Hwb` turning along the `HueArc` the gradient names, the
shorter by default. The web SHALL write the space as the gradient's interpolation method, and nothing when it is
sRGB. An artwork's gradient run
SHALL mix its stops straight, as an SVG paint server does. The CPU reference and the shader SHALL mix alike.

#### Scenario: A colour into transparent

- **WHEN** a box's gradient runs from red to transparent, drawn over nothing
- **THEN** Photon reads red at three quarters, half and a quarter of its alpha along it, (255, 0, 0, 191),
  (255, 0, 0, 127) and (255, 0, 0, 64) within 2, as Chromium 156 reads `linear-gradient(to right, red, transparent)`

#### Scenario: A half-transparent stop beside an opaque one

- **WHEN** a box's gradient runs from blue at half alpha to red, drawn over nothing
- **THEN** Photon reads (170, 0, 85, 192) at its middle, within 2

#### Scenario: A box's glow into transparent

- **WHEN** a box's radial gradient, its glow, runs from red at its centre to transparent at its radius, drawn over
  nothing
- **THEN** Photon reads (255, 0, 0, 191), (255, 0, 0, 127) and (255, 0, 0, 64) a quarter, half and three quarters
  of the way out, within 2, on the Reference backend, Metal and Vulkan

#### Scenario: Three stops through transparent

- **WHEN** a gradient toward the right runs from red through transparent to blue, drawn over white
- **THEN** both targets read (255, 128, 128) a quarter of the way along and (127, 127, 255) at three quarters,
  within 2, as Chromium 159 reads `linear-gradient(to right, #f00, transparent, #00f)`

#### Scenario: A perceptual space

- **WHEN** a gradient from red to blue names `Oklab`, and another `Oklch`
- **THEN** both targets read (140, 83, 162) at the middle of the first and (185, 0, 194) at the middle of the
  second, within 2, as Chromium 159 reads `in oklab` and `in oklch`, and the web writes `in oklab` and `in oklch`

#### Scenario: The longer arc

- **WHEN** a gradient from red to blue names `Oklch` and `HueArc.Longer`
- **THEN** both targets read (0, 146, 0) at its middle, within 2, as Chromium 159 reads `in oklch longer hue`

#### Scenario: Linear light

- **WHEN** a gradient from red to blue names `SrgbLinear`
- **THEN** both targets read (187, 0, 187) at its middle and (224, 0, 137) a quarter of the way along, within 2, which
  is also what Chromium 159 reads for `in xyz`

#### Scenario: An artwork's run

- **WHEN** an artwork's run goes from red to transparent black
- **THEN** its paint mixes straight and reads (129, 0, 0, 127) at its middle, within 2, as Chromium 156 reads the SVG
  `linearGradient`
