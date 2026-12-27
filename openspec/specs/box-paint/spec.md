# box-paint Specification

## Purpose
What a box paints from its style, the same on the web and on Photon: the layers between its edge and its child
that are neither its layout nor its shadow's depth.

## Requirements

### Requirement: A fill's edges land on whole device pixels on Photon

Photon SHALL paint an axis-aligned fill with each edge on the nearest whole device pixel under its transform, half a pixel rounding up, as a browser snaps a box's background. An axis-aligned clip SHALL land on whole device pixels the same way, as a browser snaps an overflow clip. Two fills that share an edge on a fractional device pixel SHALL NOT let the one behind show through the one in front. A fill under a transform that turns or skews it, and a disc, SHALL be painted where they are. A fill's corners SHALL keep their antialiasing, and a fill thinner than a pixel SHALL keep one pixel.

A loop's scale is a transform of the paint: a fill and a clip under it SHALL land on the device pixels they land on without it, and SHALL be scaled from there without landing on pixels again, as a browser applies a CSS transform to a box it has snapped.

#### Scenario: A swipeable row's action behind its surface, at 2.625 device pixels a dp

- **WHEN** a red action and a white surface, both 78 dp tall from the same top, are painted at 2.625 device pixels a dp
- **THEN** the pixel row at 204.75 px, which both edges cut, holds none of the action's red

#### Scenario: A closed swipeable row at 2.625 device pixels a dp

- **WHEN** a closed `SwipeableRow` 78 dp tall, whose box clips its action and its surface, is painted at 2.625 device pixels a dp
- **THEN** the pixel row its bottom edge cuts, over the action, holds none of the action's red

#### Scenario: A centred line at a half pixel

- **WHEN** a line's exact centre puts its left edge at 130.5 at one device pixel a dp
- **THEN** its fill's edge is painted at 131, and its layout keeps 130.5

#### Scenario: A round dot that pulses

- **WHEN** a dot 20 dp wide, a box with fully round corners that also clips, is scaled from 1 to 1.5 by a loop
- **THEN** in every frame its fill and its clip are as wide as they are tall, at the size the curve gives, about one centre

#### Scenario: A round box that rests on a half pixel

- **WHEN** a box 20 px wide with fully round corners is laid out at 50.5 px and nothing scales it
- **THEN** it is painted from 51 to 71, as any other box is, and a loop that scales it moves it about 61

### Requirement: Every pattern is placed in one area of the box and clipped to another

Every pattern SHALL be placed in its `Area` and clipped to its `ClipTo`, each one of the border, padding and content
areas, by default the padding area and the border area. The padding area SHALL be the border area less the border on
the sides that draw one, and the content area SHALL be the padding area less the box's padding. Each area's corner
radii SHALL be the box's radii less what was removed, never below zero. A pattern SHALL be clipped to its clip area's
rounded rectangle. On both targets, a grid SHALL start its rules at its placing area's origin, and they SHALL continue
across the clip area on every side.

#### Scenario: A grid in a bordered, rounded box (#1939)

- **WHEN** a 200 × 120 box with a 4 dp border and a corner radius of 16 sets a 50 dp grid
- **THEN** on both targets the vertical rules are at x = 4, 54, 104 and 154 and the horizontal ones at y = 4, 54 and
  104, and on Photon the pixel at the corner outside the radius is the page behind it

#### Scenario: A tile placed in the content area and clipped to the padding area

- **WHEN** a box with a 2 dp border and 10 dp of padding tiles with `Area = BoxArea.Content` and
  `ClipTo = BoxArea.Padding`
- **THEN** the first tile starts at (12, 12), no tile pixel lands on the border, and the web writes `content-box` and
  `padding-box` in the origin and clip lists

### Requirement: An artwork tile repeats from an anchor at a size, per axis

A `DrawingPattern` or an `ImagePattern` SHALL repeat its artwork over its placing area at a size:

- each of its width and height in dp, or as a fraction of the placing area, with a missing one from the artwork's
  aspect;
- or, when `Fit` is set, the artwork fitted to the placing area (`Contain`, `Cover` or `Stretch`).

Its `Anchor`, a pair of fractions, SHALL place the tile's point at that fraction at the same fraction of the placing
area, moved by `Offset` in dp. The tiles SHALL continue from there on every side, the left and the top included.

Each axis SHALL repeat as its `TileRepeat` says:

- `Repeat`: tiles across the whole clip area;
- `Once`: one tile, at the origin;
- `Spaced`: as many whole tiles as fit the placing area, the first and the last at its edges, the room left over
  shared between them, and one tile at the origin when fewer than two fit;
- `Fitted`: the tile scaled so a whole number of tiles, at least one, fills the placing area, with an auto length on
  the other axis scaled with it.

The construction SHALL refuse each of these with an `ArgumentOutOfRangeException` naming the member:

- a negative dp length, or a fraction outside (0, 1];
- a `Fit` beside a length;
- a tile with neither a length nor a fit;
- an anchor outside 0..1;
- an opacity outside 0..1;
- an empty source.

#### Scenario: The desk's tile

- **WHEN** a 1600 × 1000 dp box with no border tiles a 675 × 518 artwork with `new DrawingPattern(art, 330)`
- **THEN** the tile is 330 × 253.2444 dp, the first one's top-left corner is the box's, and five tiles show across and
  four down, the last cut by the box's edge, on both targets, and the web writes `330px auto`

#### Scenario: An anchor at the centre with an offset

- **WHEN** the same box sets `Anchor = new Point(0.5f, 0.5f)` and `Offset = new Point(12, -8)`
- **THEN** a tile's centre is at (812, 492), tiles continue left of it and above it, and the web writes
  `background-position: calc(50% + 12px) calc(50% - 8px)`

#### Scenario: A fraction of the area

- **WHEN** the same box tiles with `width: TileLength.Fraction(0.25f)`
- **THEN** the tile is 400 dp wide and 306.963 dp tall, and the web writes `25% auto`

#### Scenario: Spaced and Fitted

- **WHEN** a 1000 dp wide box repeats a 300 dp tile `Spaced` across, and another `Fitted` across
- **THEN** the first shows three whole tiles at x = 0, 350 and 700, and the second three tiles 333.3333 dp wide, with
  the height scaled by the same factor, on both targets

#### Scenario: Refusals

- **WHEN** a tile is built with `width: 330` and `Fit = ImageFit.Cover`, or with `Anchor = new Point(1.5f, 0)`
- **THEN** the construction throws `ArgumentOutOfRangeException` naming `Fit`, or naming `Anchor`

### Requirement: A pattern attached to the window stays still while the content scrolls

A pattern with `Attachment = TileAttachment.Window` SHALL be placed against the window instead of its placing area, and
still clipped to its box's clip area. The web SHALL write `background-attachment: fixed` for its layers. Photon SHALL
place it against the window on every shell. On both targets, a window-attached pattern in a box that has a transform,
or that is under one, SHALL paint as attached to its box, as CSS Transforms says. A scroll is not a transform for this
rule.

#### Scenario: A desk inside a scroller

- **WHEN** a tiled box with a window attachment inside a `ScrollView` is scrolled by 300 dp on Photon
- **THEN** the tile's pixels at a given window position are the same before and after the scroll, and the box's
  content moved

#### Scenario: The web

- **WHEN** the same box is lowered on the web
- **THEN** its attachment list holds `fixed` for the tile's layer and `scroll` for every other layer

#### Scenario: Under a transform

- **WHEN** the scrolled box sits inside a box with `Transform = Transform2D.Rotate(2)`
- **THEN** on Photon its tile moves with the box, as a box attachment does

### Requirement: A vector tile is painted at its opacity, its tint answering currentColor

A `DrawingPattern` SHALL paint at its `Opacity` as one composited picture, so overlapping shapes inside it do not
double-blend. The shapes the artwork leaves as `currentColor` SHALL take its tint, or the theme's `TextPrimary` when it
has none.

#### Scenario: Half opacity

- **WHEN** an opaque white tile at `Opacity = 0.5f` is drawn over a black background
- **THEN** on Photon each pixel is 128, half the encoded value, as the web draws it (#1953), and the web writes the
  tile's shapes inside one group at `opacity='0.5'`

### Requirement: A raster tile repeats the image source an Image node takes

An `ImagePattern` SHALL take the same source string `Image` takes, and `DarkSource` for the dark mode. It SHALL be sized
in dp, by a fraction, or by a fit, never by its pixels. The web SHALL write it as `url("…")` with the source escaped
as a CSS string. Photon SHALL decode it through the host's image loader, sharing the cache with `Image` nodes, and
resample it once to the tile's device size. A host with no image loader SHALL draw no image tile. An `ImagePattern`
SHALL have no opacity of its own.

#### Scenario: A raster tile on both targets

- **WHEN** a box tiles `new ImagePattern("img/linen.png", 120)` over a 60 × 40 px image at 2 device pixels a dp
- **THEN** the web writes `url("img/linen.png")` and `120px auto`, and Photon draws one `TiledTexture` command whose
  texture is 240 × 160 px

#### Scenario: A dark source

- **WHEN** the tile sets `DarkSource = "img/linen-dark.png"` and the app is in dark mode
- **THEN** Photon composites the dark image, and the web's computed `background-image` is the dark URL

### Requirement: The web writes a tile's layer identically from SSR and from the twin

The web SHALL lower a vector tile to `url("data:image/svg+xml,…")`, holding the artwork as a standalone SVG at the
tile's size. The data URL SHALL encode exactly `%`, `#`, `"`, `<`, `>`, every control character, and every non-ASCII
character as its UTF-8 bytes, with uppercase hexadecimal digits. Each `background-*` list SHALL hold one entry per
layer, be written only when one of its entries is not the default, and be padded with the other layers' defaults. The
server's lowering and the runtime's twin SHALL write the same bytes, so the same style hashes to the same atomic class.

#### Scenario: The same class on both producers

- **WHEN** the parity fixture's tiled box, with a grid, a vector tile and an image tile, is lowered by the C# realizer
  and replayed through the twin
- **THEN** both write the same seven background lists and the same atomic class names

#### Scenario: The encoding table

- **WHEN** every code point from 0 to 127, `é` and `€` are encoded by both producers
- **THEN** both write the same text, `é` is `%C3%A9`, `#` is `%23`, and a space, `'`, `(` and `)` are left as they are

### Requirement: A layer that varies by mode or contrast follows the palette's decision on the web

When a layer's image is the same in every mode and contrast, the web SHALL write it directly. When it varies, the
element SHALL carry one custom property per variant, valid only while the theme's toggles on `:root` select it. The
layer SHALL read them through nested `var()` fallbacks. The theme's stylesheet SHALL set the toggles `--eq-on-light`,
`--eq-on-dark`, `--eq-on-std` and `--eq-on-more` under the same selectors that choose `Image.DarkSource`'s artwork:
the declared mode, else the system's, a live `data-theme` over both, and `prefers-contrast: more`.

#### Scenario: A declared dark mode and a live toggle

- **WHEN** an app declares the dark mode and a page tiles with a tint whose dark colour differs from its light one
- **THEN** the box's computed `background-image` is the dark URL, and setting `data-theme="light"` makes it the light
  one without a render

### Requirement: Photon draws each tile layer as one repeating draw, crisp at the device's scale

Photon SHALL composite each tile once into an RGBA texture whose size is the tile's size in device pixels, rounded up:

- from a vector, its shapes' solid and two-stop gradient paints resolved as a `Drawing` resolves them;
- from a raster, the decoded image resampled.

The texture SHALL be cached by what was composited, its device size and the resolved tint.

Photon SHALL draw each tile layer with one `TiledTexture` command over its clip area, whatever the number of tiles. The
command SHALL sample with linear filtering and repeat addressing, so every device pixel samples exactly one position of
one period. The period and the phase SHALL be the exact ones, never rounded to a device pixel, as Chromium draws a
background tile. A change of the device's
scale SHALL composite the tile again. A host with no rasterizer SHALL draw no vector tile.

#### Scenario: A full-window desk

- **WHEN** a 2560 × 1440 dp box is tiled with a 330 dp tile
- **THEN** the display list holds one `TiledTexture` command for the tile, inside one clip

#### Scenario: No seam at a fractional scale

- **WHEN** an opaque single-colour square tile repeats over a box at 2.625 device pixels a dp on the Reference backend
- **THEN** every pixel inside the box is the tile's colour

#### Scenario: No drift from the exact geometry

- **WHEN** a 330 dp tile repeats from the box's origin at 2.625 device pixels a dp
- **THEN** the tenth tile starts at 7796.25 device pixels, not at 7794

#### Scenario: The cache

- **WHEN** the same tiled box is drawn in two frames, then once more after the render scale changes from 2 to 3
- **THEN** the artwork is composited once for the first two frames and once again for the third

### Requirement: A corner's gradient line is CSS's on both targets

A box's linear gradient toward a corner SHALL run along the line CSS places for that corner keyword, on Photon as on the
web: through the box's centre, perpendicular to the diagonal through the other two corners, from where the line through
the opposite corner meets it to where the line through the named corner does. The gradient's middle SHALL therefore pass
through the other two corners. A text's gradient SHALL take the same line across the text's box.

#### Scenario: A wide box toward the bottom right

- **WHEN** a 400 by 240 box's gradient runs from black to white toward the bottom right
- **THEN** Photon reads 127 at the top-right corner, 128 at the bottom-left one and 96 at (300, 0), within 2, as
  Chromium 156 reads them, on the Reference backend, Metal and Vulkan

#### Scenario: A tall box toward the bottom right

- **WHEN** a 240 by 400 box's gradient runs from black to white toward the bottom right
- **THEN** Photon reads 127 at the top-right corner, 128 at the bottom-left one and 96 at (0, 300), within 2

#### Scenario: Toward the bottom left

- **WHEN** a 400 by 240 box's gradient runs from black to white toward the bottom left
- **THEN** Photon reads 127 at the top-left corner, 128 at the bottom-right one and 95 at (100, 0), within 2

#### Scenario: A text's gradient toward the bottom right

- **WHEN** a text whose box is wider than it is tall takes a gradient toward the bottom right
- **THEN** its paint's line puts the box's top-right corner at the line's middle, and the paint mixes premultiplied

### Requirement: A gradient's stops mix as the web draws them

A brush's gradient of either kind and a text's gradient SHALL mix their stops premultiplied in sRGB on Photon, as a
CSS gradient does: each colour weighed by its alpha, and the mix divided by the mixed alpha. An artwork's gradient
run SHALL mix its stops straight, as an SVG paint server does. The CPU reference and the shader SHALL mix alike.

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

#### Scenario: An artwork's run

- **WHEN** an artwork's run goes from red to transparent black
- **THEN** its paint mixes straight and reads (129, 0, 0, 127) at its middle, within 2, as Chromium 156 reads the SVG
  `linearGradient`

### Requirement: A subtree fades along a mask from a closed set that every realizer draws

`OpacityMask(OpacityGradient gradient, VisualNode child)` SHALL composite its child as one group and multiply it, at every point, by the
mask's opacity there. `OpacityGradient`'s kinds SHALL be `LinearOpacityGradient` and `RadialOpacityGradient` and no other: a type outside the
vocabulary's assembly SHALL NOT be able to derive from `OpacityGradient`, and every realizer SHALL draw a mask through
`IOpacityGradientVisitor<TState, TResult>`, so adding a kind is a build error in every realizer that does not draw it, and a type
error in the runtime's twin.

The gradient's box SHALL be the node's bounds. A `LinearOpacityGradient`'s angle SHALL be in degrees clockwise from "toward the
top", its gradient line through the box's centre with length |W·sin θ| + |H·cos θ|. A `RadialOpacityGradient`'s centre SHALL be
fractions of the box, and its ellipse SHALL be sized by its `RadialExtent`: fractions of the box per axis, dp, or the
closest side, the farthest side, the closest corner or the farthest corner, as CSS Images 3 sizes an ellipse.

A mask SHALL take any number of stops, one or more, and resolve them as CSS Images 4 resolves color stops: a stop whose
offset is below an earlier stop's SHALL move up to the largest earlier offset, repeated offsets SHALL make a hard step,
offsets outside 0..1 SHALL be kept, and a single stop SHALL be that opacity everywhere. The opacity SHALL be piecewise
linear between the resolved stops, the first stop's before it and the last stop's after it. Both targets SHALL draw
the resolved list, and the web SHALL write it rather than the stops as given.

Every number a mask is given SHALL be finite and at most a million either way (`OpacityGradient.MaxMagnitude`): a
stop's offset, a linear mask's angle, a radial's centre, and a `Fraction` or `Dp` extent's two values. Nothing else
SHALL be refused: an out-of-order, a repeated or an out-of-range offset is CSS's, resolved as CSS resolves it, and no
number of stops is refused.

#### Scenario: Cura's hero field

- **WHEN** a white 400 × 300 box over black is wrapped in `OpacityMask(new RadialOpacityGradient(new(0.7f, 0.35f),
  RadialExtent.Fraction(0.7f, 0.7f), [new(0.35f, 1), new(0.76f, 0)]), box)`
- **THEN** at every pixel centre the opacity is within 1/255 of the analytic value on Photon's Reference backend, and
  within 0.5/255 in Chrome 157 and Firefox 159, where the web writes `radial-gradient(70% 70% at 70% 35%,
  rgb(0 0 0 / 1) 35%, rgb(0 0 0 / 0) 76%)`

#### Scenario: Closest side on a wide box

- **WHEN** a 400 × 240 box is masked by `RadialOpacityGradient(new(0.5f, 0.5f), RadialExtent.ClosestSide, [new(0, 1), new(1, 0)])`
- **THEN** the ellipse's radii are 200 and 120 on both targets, and the web writes
  `radial-gradient(closest-side at 50% 50%, …)`

#### Scenario: A linear mask at 135 degrees

- **WHEN** a 400 × 240 box is masked by `LinearOpacityGradient(135, [new(0, 1), new(1, 0)])`
- **THEN** the gradient line is 452.548 dp long, the top-left corner is opaque and the bottom-right transparent, on
  both targets, and the web writes `linear-gradient(135deg, rgb(0 0 0 / 1) 0%, rgb(0 0 0 / 0) 100%)`

#### Scenario: A hard stop

- **WHEN** a mask's stops are `[new(0.5f, 1), new(0.5f, 0)]`
- **THEN** each pixel centre is fully opaque or fully transparent on both targets, as the browsers draw it

#### Scenario: Stops resolved as CSS resolves them

- **WHEN** a linear mask's stops are `[new(0.6f, 1), new(0.3f, 0)]`, or `[new(-0.5f, 1), new(1.5f, 0)]`, or
  `[new(0.3f, 0.5f)]`
- **THEN** the first is opaque up to 60% and transparent from it, the second is 0.75 at the start and 0.25 at the end,
  and the third is 0.5 everywhere, on both targets, as Chrome 157 and Firefox 159 draw the same CSS within 0.95/255

#### Scenario: Eight stops

- **WHEN** a mask has eight stops of alternating opacities
- **THEN** both targets draw the piecewise-linear opacity within 1/255 of the analytic value at every pixel centre

#### Scenario: Refusals

- **WHEN** a mask is given no stop, an opacity of 1.2, a non-finite offset, a non-finite centre, a non-finite angle,
  or a `Fraction` extent of 0
- **THEN** its constructor throws `ArgumentOutOfRangeException` naming the parameter (`stops`, `center`, `angle`, `x`
  or `y`), in C# and in the runtime's twin alike

#### Scenario: A number past a million

- **WHEN** a mask is given an offset, an angle, a centre, a `Fraction` or a `Dp` value of 1,000,001 or −1,000,001, or a
  float's largest value
- **THEN** its constructor throws `ArgumentOutOfRangeException` naming the parameter, in C# and in the twin, and a
  million itself is held and written as `100000000%` by both web writers, never as `Infinity%`

#### Scenario: A hundred thousand stops

- **WHEN** a mask has 100,000 stops
- **THEN** both targets draw it, Photon on the Reference backend within 1/255 of `OpacityGradient.OpacityAt` at every
  pixel centre and on Metal and Vulkan within the GPU parity tolerance of the Reference, and a frame of it over a
  million device pixels is drawn in seconds, the stop at a pixel found by a binary search

#### Scenario: More stops than a texture holds

- **WHEN** a mask has more stops than Photon's stop texture holds (4096 × 2048, the texture every device can hold)
- **THEN** Photon draws it with the stops resampled by index to that many, the first and the last kept and each drawn
  stop one of the given ones, and no frame throws

### Requirement: A mask changes neither layout nor where the subtree takes the pointer

An `OpacityMask` node SHALL be layout-transparent: its parent SHALL size, floor and shrink it as it would its child. A mask
SHALL NOT change any hit test: a point where the mask's opacity is zero SHALL take the press, the hover and the pointer
it took without the mask, on both targets. A box that paints nothing SHALL take no press through an `OpacityMask` or
any other layout-transparent wrapper around it, on both targets. What the child draws outside the node's bounds SHALL
be cut, on both targets.

#### Scenario: A press where the mask hides everything

- **WHEN** a `Pressable` sits where a mask's opacity is zero and the point is pressed
- **THEN** on Photon, driven through `PhotonHost` across a frame, the press reaches the `Pressable`; and in Chrome and
  Firefox `elementFromPoint` at that point returns the pressable's element

#### Scenario: A mask around a box that paints nothing, in a stack

- **WHEN** a `Stack` holds content and, above it, an `OpacityMask` around a box that fills the stack and paints
  nothing
- **THEN** a press on the content reaches it: on the web neither the layer's element nor the box is a target, and on
  Photon the box registers none

#### Scenario: A child that overflows

- **WHEN** a masked box's child is positioned 40 dp outside it, or the box casts a spread shadow
- **THEN** nothing of either is drawn outside the masked node's bounds, on both targets

#### Scenario: A fill child

- **WHEN** an `OpacityMask` holds a box whose width is `Fill` inside a row
- **THEN** the wrapper element fills the row on the web, as the box would alone, and Photon lays out the same width

### Requirement: Photon composites a masked subtree once, crisp at any scale and under any transform

Photon SHALL render a masked subtree into one layer and composite it once, multiplying each texel by the mask's
opacity evaluated at the device pixel in the node's local space, so overlapping children never double-blend, the mask
follows the node's transform and is exact at any scale. The stops SHALL be read texel by texel, unfiltered, from a
2D stop texture of 32-bit floats, rows of 4096 offsets and as many rows of opacities, cached per host by the value of
the stops drawn, so a mask that does not change uploads nothing after its first frame. The stop at a pixel SHALL be
found by a binary search over the offsets, which never decrease, on every backend. Nothing SHALL be allocated for a
list of stops before its count is set against what the texture holds, and a masked layer that has no stops to read
SHALL draw nothing on every backend, the Reference included. The Reference backend SHALL be normative, and Metal and Vulkan SHALL match it within the
GPU parity tolerance on the offscreen path. A live window SHALL draw the same once its present path renders layers
offscreen (#1952).

#### Scenario: Under a rotation and a scale

- **WHEN** the hero's masked box is drawn under a 30° rotation at 2.625 device pixels a dp
- **THEN** the opacity at every pixel centre is within 1/255 of the mask's value at that pixel's local point

#### Scenario: A hard stop on the GPU

- **WHEN** the `opacity-mask-layer` golden's hard-stop mask is drawn on Metal and on Vulkan
- **THEN** each pixel centre is fully opaque or fully transparent, as on the Reference backend

#### Scenario: The stop texture is cached

- **WHEN** two masks with equal resolved stops are drawn for a hundred frames
- **THEN** one stop texture is created and uploaded once, and a mask whose stops differ in one float gets its own

#### Scenario: Nested with a group opacity

- **WHEN** a masked box sits inside a box of opacity 0.5, and another masked box holds one
- **THEN** each pixel is the product of both alphas, within 1/255, and overlapping children inside either do not
  double-blend

### Requirement: Cura's azulejo is held by one golden both targets are compared with

The azulejo SHALL be written in C# with the vocabulary alone: a `DrawingPattern` over a 58 × 58 `VectorDrawing` of two
2 dp bands, a centre circle of radius 5.1265 and four corner circles of radius 26.658, under an `OpacityMask`. One image per
scene, written by Photon's Reference backend, SHALL be the golden: Photon SHALL match it within 2/255 per channel,
and the web, served and drawn by Chrome in CI, SHALL match it within the tolerances the design records. Cura's dark
slabs SHALL be scenes of their own, compared across targets as the hero is, since both targets blend translucency
alike (#1953).

#### Scenario: The fade's probe

- **WHEN** a white box under each mask kind is drawn on a transparent ground at a device scale of 2 by Photon and by
  Chrome from the served sample
- **THEN** both alpha channels are within 2/255 of the golden at every pixel

#### Scenario: The hero's field

- **WHEN** the hero's field is drawn over the page's cream by both targets
- **THEN** both match the golden within 4/255 per channel at 99% of pixels and within the recorded edge bound at
  any, and a mask written at 60% instead of 70% on either target fails the comparison

#### Scenario: The dark slabs

- **WHEN** the caregivers' quote, the pre-registration and the final call are each drawn on the page's cream by both
  targets
- **THEN** each matches its golden within 4/255 per channel at 99% of pixels and within the recorded slab edge bound
  at any, where the goldens Photon drew blending in linear light were up to 55/255 from Chrome, 7% to 29% of the
  pixels beyond 4/255

### Requirement: A box's fill is a brush from a closed set that every realizer draws

`BoxStyle.Background`, `StyleDiff.Background` and `FlexNode.Background` SHALL take a `Brush`, whose kinds are
`SolidBrush`, `LinearGradient`, `RadialGradient`, `GridPattern`, `DrawingPattern`, `ImagePattern` and
`LayeredBrush`, and no other. A type outside the vocabulary's assembly SHALL NOT be able to derive from `Brush`,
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

- **WHEN** an eighth kind is added to `Brush` and `IBrushVisitor` gains its method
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
be a hard step. Before the first stop the colour SHALL be the first stop's, and after the last the last's. Two
gradients of one kind SHALL be equal when their members and their stops are, in order.

The construction SHALL refuse, with an `ArgumentOutOfRangeException` naming its parameter: no stops, or an offset that
is not finite or lies past a million either way.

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

#### Scenario: Refusals

- **WHEN** a gradient is built with no stops, or with a stop at an offset that is not a number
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

`Gradient.ColorAt` SHALL be the normative colour at a position along a gradient, from its resolved stops.
`Gradient.Sampled` SHALL be the stops a target that mixes premultiplied in sRGB draws: the resolved stops.

Photon SHALL draw a gradient of any number of stops from a stop table: a data texture every backend reads texel by
texel, never through a sampler, finding a position's stop by a binary search. A list longer than the texture any
device holds SHALL be resampled, never refused. A gradient of two stops SHALL be drawn from the draw's own
uniforms, as before. A text's gradient SHALL be drawn from the same table. The Reference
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

### Requirement: A box's own blur is the browser's on both targets

A box that sets `BoxStyle.Blur` SHALL be drawn blurred by a Gaussian whose standard deviation is that many logical pixels, on
the web and on Photon. The blur SHALL take everything the box draws: its shadow, its background, its border and its children.
It SHALL run past the box's bounds, and SHALL be applied inside the box's transform, before the box's opacity and before what
clips the box, as CSS orders a `filter`. What stands past an edge of the surface SHALL cast its glow inside it. A box beside
an edge SHALL be blurred as it is away from one. The web SHALL
lower it to `filter: blur()`, and Photon SHALL draw the same pixels within 4 of a channel's 255. Photon MAY draw a deviation
past 375 device pixels as that one. A `Transition` of `StyleChannels.Filters` SHALL glide it.

#### Scenario: A disc 100 px wide

- **WHEN** a black disc 100 px wide on a white page has a blur of 4, 16 or 64 px, at a device scale of 1 or 2
- **THEN** every point Photon draws of the row through its middle is within 4 of what Chrome draws

#### Scenario: Two radii that shared a depth

- **WHEN** a box has a blur of 20 px and another one of 64 px
- **THEN** the second is blurred further than the first

#### Scenario: A box past the edge of the window

- **WHEN** a box with a blur of 64 px starts where the window ends
- **THEN** its glow is drawn in the window

#### Scenario: A box beside the edge of the window

- **WHEN** a box with a blur of 12 or 40 px stands in a corner of the window
- **THEN** each of its pixels is within 1 of what it is in the middle of the window

#### Scenario: A blurred box inside a box that clips

- **WHEN** a box with a blur stands inside a box that clips it
- **THEN** each pixel inside the clip is within 1 of what it is with no clip, and there is no glow outside

#### Scenario: A blurred box that is half transparent

- **WHEN** a box has a blur and an opacity of a half
- **THEN** each pixel is half of the blurred box's, over what is behind it

### Requirement: A shadow's numbers mean the same on every target

A `ShadowSpec` SHALL state its offset on both axes, its blur, its spread, its colour and whether it is inside the
box, and every realizer SHALL draw it by one definition. The offsets are physical: a positive `OffsetX` casts to
the right and a positive `OffsetY` down, whatever the reading direction. The blur SHALL be a Gaussian whose standard
deviation is half the blur, and a blur of zero a sharp edge. The spread SHALL move the shape's straight edges
outward for an outer shadow and inward for an inner one, and its corners by the same amount, a corner whose radius
is below the spread taking the spread multiplied by `1 + (r - 1)³`, `r` being the radius over the spread, so that a
square corner stays square. Photon's shadow SHALL be within 0.02 of full coverage of that Gaussian at every pixel.

#### Scenario: Photon's blur is the Gaussian's

- **WHEN** an outer shadow of blur 8 is drawn by the Reference backend around a box of 80 by 48 with a corner
  radius of 0, 4, 12 or 24, and the box's coverage is blurred numerically by a Gaussian of standard deviation 4
- **THEN** no pixel of the two differs by more than 0.02 of full coverage

#### Scenario: The corner of a blurred square

- **WHEN** an outer shadow of blur 16 and no offset is drawn around a square-cornered box
- **THEN** the pixel diagonally outside the box's corner carries between 0.20 and 0.25 of the shadow's alpha, on
  Photon as in a browser, where a function of the distance to the edge alone gives near a half

#### Scenario: A spread keeps a square corner square

- **WHEN** a square-cornered box casts `new ShadowSpec(0, 0, 0, 10, black)`
- **THEN** the pixel 9 right and 9 down of its bottom right corner is black on both targets

#### Scenario: A spread wider than a corner

- **WHEN** a box with a corner radius of 10 casts a shadow of spread 20
- **THEN** the shadow's corner radius is 27.5 on both targets

#### Scenario: A shadow cast sideways

- **WHEN** a box casts `new ShadowSpec(-6, 0, 16, 0, c)` on a page that reads right to left
- **THEN** the shadow lies to the left of the box on both targets

### Requirement: A box's shadows are one list, the first on top

A box SHALL have one list of shadows: its own `Shadows` in the order written, then the list of its `Elevation`.
Every realizer SHALL paint the first of the list on top of the ones after it. The web SHALL write the list as one
`box-shadow`, an inner shadow as `inset`, and Photon SHALL paint each kind from its last to its first.

#### Scenario: Two rings

- **WHEN** a box with no fill sets `Shadows = [new ShadowSpec(0, 0, 0, 10, red), new ShadowSpec(0, 0, 0, 20, blue)]`
- **THEN** the pixel 5 out of its edge is red and the pixel 15 out is blue, in a browser and on Photon

#### Scenario: A ring over a level

- **WHEN** a box at elevation 3 sets `Shadows = [new ShadowSpec(0, 0, 0, 1, ring)]`
- **THEN** the ring's pixels are `ring` alone, the level's shadow under them, on both targets

### Requirement: An outer shadow is painted outside its box alone

An outer shadow SHALL be painted outside the box's edge and never under the box, on every target, so that a box
with no fill or a translucent one shows what is behind it and not its own shadow.

#### Scenario: A box with no fill

- **WHEN** a box with no fill casts `new ShadowSpec(0, 0, 0, 10, black)` over a white page
- **THEN** the pixel at the box's centre is white on both targets

#### Scenario: A translucent box

- **WHEN** a box filled with white at half alpha casts a shadow of blur 16 and an offset of 8 down over a blue page
- **THEN** the pixel at the box's centre is white over blue at half alpha, with nothing of the shadow in it, on both
  targets

### Requirement: An inner shadow is painted inside the box's border alone

A shadow whose `Inner` is set SHALL take the shape of the box inside the room its border takes, SHALL be painted
inside that shape only, over every layer of the box's fill and under its border, and SHALL stay inside the shape's
rounded corners. With no blur it SHALL be crisp at a fraction of a pixel.

#### Scenario: The highlight a glossy button carries

- **WHEN** a box with a fill, a corner radius of 8 and `Shadows = [new ShadowSpec(0, 1, 0, 0, white) { Inner = true }]`
  is drawn
- **THEN** its top row is white, the row below is the fill, and the pixel at its corner, outside the rounded
  corner, is the page behind it, on both targets

#### Scenario: Inside a border

- **WHEN** a box with a 3 dp border in red sets `Shadows = [new ShadowSpec(0, 0, 0, 4, black) { Inner = true }]`
- **THEN** from its edge inward a row holds 3 red pixels, 4 black ones, then the fill, on both targets

#### Scenario: The web

- **WHEN** either box is lowered on the web
- **THEN** its `box-shadow` carries the layer with `inset`, after the outer layers

### Requirement: An elevation level is the list of shadows its theme states

`IAppTheme.Elevation(level)` SHALL answer the list of shadows of that level, the first on top, and an empty list
for a level that casts none. `PhotonTheme` SHALL answer one shadow a level, its own. `MaterialTheme` SHALL answer
Material's two, the ambient shadow over the key one, with the numbers of Google's published elevation. The list
SHALL reach the browser with the theme.

#### Scenario: Material's third level

- **WHEN** `MaterialTheme.Instance.Elevation(3)` is read
- **THEN** it holds an ambient shadow of offset 4 down, blur 8 and spread 3, and a key shadow of offset 1 down and
  blur 3, in that order

#### Scenario: Photon's own

- **WHEN** `PhotonTheme.Instance.Elevation(3)` is read
- **THEN** it holds one shadow, of offset 6 down, blur 16 and spread -2

#### Scenario: No level

- **WHEN** a theme is asked for level 0
- **THEN** it answers an empty list, and a box at that level draws no shadow of its level

#### Scenario: A card on the web

- **WHEN** a card at elevation 3 is served under `MaterialTheme` and opened in a browser
- **THEN** its computed `box-shadow` lists the two layers of the level

### Requirement: The authors' shadows are drawn alike on both targets

A shadow list written from a design language's own values SHALL be drawn alike on the web and on Photon, each
scene held by one golden both targets are compared with and by a pixel assertion beside it.

#### Scenario: Polaris's button

- **WHEN** a box sets the three inner shadows of Polaris's `shadow-button`
  (`0 -1 0 0 #b5b5b5`, `0 0 0 1 rgba(0, 0, 0, 0.1)`, `0 0.5 0 1.5 #FFF`)
- **THEN** both targets draw the same rim: the row inside its bottom edge is `#b5b5b5`, which the list's first
  layer paints over the ring

#### Scenario: Polaris's hovered primary button

- **WHEN** a box sets the five shadows of `shadow-button-primary-hover`, four inner and one outer, in one list
- **THEN** both targets draw the four inside the box and the one outside it

#### Scenario: Ant Design's drawer

- **WHEN** a panel at the end of the window sets `-6 0 16 0`, `-3 0 6 -4` and `-9 0 28 8` at 0.08, 0.12 and 0.05
- **THEN** both targets shade the window to the panel's left and nothing to its right

#### Scenario: Cura's stamp

- **WHEN** a box sets `Shadows = [new ShadowSpec(0, 0, 0, 5, white) { Inner = true }, new ShadowSpec(0, 0, 0, 6.5f, green) { Inner = true }]`
- **THEN** both targets draw 5 pixels of white inside its edge, then a ring of green a pixel and a half wide

### Requirement: A shadow no target could draw alike is refused where it is written

`BoxStyle.Shadows` and `StyleDiff.Shadows` SHALL refuse a shadow whose blur is below zero, naming the member, since
a browser drops the whole list for it and Photon would draw the rest.

#### Scenario: A negative blur

- **WHEN** a `BoxStyle` is written with `Shadows = [new ShadowSpec(0, 2, -1, 0, c)]`
- **THEN** the construction throws an `ArgumentOutOfRangeException` naming `Shadows`

### Requirement: A box's border is one value of four sides

`BoxStyle.Border` SHALL be a `Border` of four `BorderSide`s, start, top, end and bottom, each a width, a colour and
a line, the start and the end following the reading direction. A border SHALL be written as one side for all, as
some sides by `Border.Only`, or as four. A width below zero SHALL be refused where it is written. Every realizer
SHALL draw each side in its own width, colour and line.

#### Scenario: Fluent's input

- **WHEN** a box with a corner radius of 4 sets `Border = new Border(stroke, stroke, stroke, accessible)`, each side
  1 wide
- **THEN** both targets draw its start, top and end sides in `stroke` and its bottom side in `accessible`

#### Scenario: A rule under a header

- **WHEN** a box sets `Border = Border.Only(BorderSides.Bottom, 1, c)`
- **THEN** both targets draw one line along its bottom edge, and the web writes a width for that side alone

#### Scenario: A page that reads right to left

- **WHEN** a box sets `Border = Border.Only(BorderSides.Start, 4, accent)` on a page that reads right to left
- **THEN** both targets draw the bar along its right edge

#### Scenario: A negative width

- **WHEN** `new Border(-1, c)` is written
- **THEN** it throws an `ArgumentOutOfRangeException` naming the width

### Requirement: A border's corners are shaped as its sides' widths say

A border SHALL fill the band between the box's rounded rectangle and the one inside it, whose edges are inset by
each side's width and whose corners keep the box's radius less the two widths that meet there, one on each axis,
never below zero. Two sides of different widths SHALL meet in a corner that changes width smoothly, and a side
that meets no side SHALL run out to nothing around the corner, on every target.

#### Scenario: A side alone on a rounded box

- **WHEN** a box with a corner radius of 20 sets `Border = Border.Only(BorderSides.Bottom, 6, black)`
- **THEN** the pixel 10 above its bottom edge and 4 in from its left edge is black on both targets, and the pixel 8
  above its bottom edge at its middle is not

#### Scenario: Two widths

- **WHEN** a box with a corner radius of 24 has a top side of 8 and an end side of 16
- **THEN** the inner edge of the corner between them is an ellipse's arc, 8 across and 16 down, on both targets

#### Scenario: A width beyond the radius

- **WHEN** a box with a corner radius of 4 sets a border of 8 on every side
- **THEN** its inner corners are square on both targets

### Requirement: Two colours meet on the line between the corners

Where two sides of different colours meet, the border SHALL change colour on the straight line from the box's
corner to the corner of the shape inside the border, whatever the two widths and whatever the radius, a pixel on
the line a mix of the two, on every target.

#### Scenario: Equal widths on a square box

- **WHEN** a square-cornered box has a border of 16 in red on its top and green on its end
- **THEN** the pixel 4 below its top edge and 12 in from its end is red, the pixel 12 below and 4 in is green, on
  both targets

#### Scenario: Unequal widths

- **WHEN** the top side is 8 and the end side 24
- **THEN** the pixel 2 below the top edge and 18 in from the end is red, and the pixel 6 below and 6 in is green, on
  both targets

#### Scenario: A rounded corner

- **WHEN** the box has a corner radius of 24 and a border of 16
- **THEN** the middle of the band is green at 44 degrees from the horizontal and red at 55, on both targets

### Requirement: A dashed and a dotted line follow one rule

A side whose line is `BorderLine.Dashed` SHALL be drawn as square-ended dashes and one whose line is
`BorderLine.Dotted` as dots one width across, square up to 3 wide and round above. Photon SHALL draw the lengths
measured in the browser: for a dashed side below 3 wide, dashes of three widths and gaps of two; from 3 up, dashes of
two widths and gaps of one; for a dotted side, gaps of one width. The widths that choose between these, and between
square and round dots, SHALL be device pixels, as the measured browser chooses them. A side of a square-cornered box,
and each side of a border whose sides differ, SHALL begin and end on a whole dash, the gaps of dashes and of round dots
taking up what its length leaves; a side too short for two dashes and the gap between them SHALL be drawn whole.
Along such a side square dots SHALL stay one width apart, so that none of them reads grey, and what the length leaves
SHALL be taken at its ends, as the measured browser takes it. A border with four sides alike on a rounded box SHALL
carry one pattern around its centre line, closed on itself. The web SHALL write the side's
line and leave its lengths to the browser.

#### Scenario: A dashed side of 1

- **WHEN** a square-cornered box 300 wide sets `Border = new Border(1, black, BorderLine.Dashed)` at scale 1
- **THEN** Photon draws runs of 3 pixels and gaps of 2 along its top side, beginning and ending on a run, each
  within a pixel of what the measured browser draws

#### Scenario: A dashed side of 4

- **WHEN** the same box's border is 4 wide
- **THEN** Photon draws runs of 8 pixels and gaps of 4

#### Scenario: A dashed side of 2 at scale 2

- **WHEN** the same box's border is 2 wide and dashed, at scale 2
- **THEN** Photon draws runs of 8 device pixels and gaps of 4

#### Scenario: A dotted side of 3

- **WHEN** the same box's border is `BorderLine.Dotted` and 3 wide
- **THEN** Photon draws square dots 3 pixels across, 3 pixels apart

#### Scenario: A dotted side of 1 whose length leaves a pixel

- **WHEN** a square-cornered box 40 wide sets a dotted border 1 wide, at scale 1
- **THEN** every pixel of its top side is black or white, the first two black and then every other one, as the
  measured browser draws it

#### Scenario: A dotted side of 6

- **WHEN** the same box's border is `BorderLine.Dotted` and 6 wide
- **THEN** Photon draws round dots 6 pixels across

#### Scenario: Around a corner

- **WHEN** a box with a corner radius of 12 sets a dashed border
- **THEN** the dashes follow the corner's curve on both targets

### Requirement: A border says where it sits against the box's edge

`Border.Align` SHALL place a border inside the box's edge (the default), centred on it or outside it, and
`Border.Overlay` SHALL draw it over the box and its content. The box's corner radius SHALL be its edge's wherever
the border sits, and a square corner SHALL stay square. An aligned or overlaid border whose sides differ in width,
colour or line SHALL be refused where it is written, naming the member. A border that is inside and no overlay
SHALL be drawn under the box's content, and every other over it.

#### Scenario: Outside

- **WHEN** a box with a corner radius of 12 sets `Border = new Border(4, black) { Align = BorderAlign.Outside }`
- **THEN** the four pixels outside its edge are black and the pixel inside its edge is not, the border's outer
  corner rounded at 16, on both targets

#### Scenario: Centred

- **WHEN** the same border is `BorderAlign.Center`
- **THEN** two pixels on each side of the box's edge are black on both targets

#### Scenario: An overlay over content

- **WHEN** a box with no padding and `Border = new Border(2, black) { Overlay = true }` holds an image that fills it
- **THEN** the two pixels inside the box's edge are black, over the image, on both targets

#### Scenario: Sides that differ

- **WHEN** `Border.Only(BorderSides.Bottom, 2, c) with { Overlay = true }` is written
- **THEN** it throws an `ArgumentException` naming `Overlay`

### Requirement: A border leaves a gap for a child that sits on it

A `BorderCutout` SHALL lay out as its child, draw nothing of its own, and be realized by every realizer. The box that
claims a `BorderCutout` SHALL be the nearest box around it whose border states `Cutout` at rest or in a state. That
box SHALL NOT draw its border, on the top side where the `BorderCutout`'s laid out rectangle starts above the inner
edge of that side, and on the bottom side where it ends below the inner edge of that one, along the rectangle grown by
the node's `Padding` at each end. The gap SHALL NOT enter a corner or a side: it is kept between the larger of the
radius and the side's width from each end. The rest of the border SHALL be drawn as without it. The rectangle SHALL be
the one layout gave the child, before any transform. What is behind the box SHALL show through the gap. A box that
states `Cutout` and claims no `BorderCutout` SHALL be refused where it is realized, naming the member. A
`BorderCutout` that no box claims SHALL be only its child. An email SHALL draw the border whole.

#### Scenario: A label on the top edge

- **WHEN** a box 200 wide with `Border = new Border(1, outline) { Overlay = true, Cutout = true }` and a radius of 4
  holds a `BorderCutout(label, padding: 4)` laid out from 16 to 76 across its top edge
- **THEN** both targets draw no outline from 12 to 80 on the top side, draw it at 10 and at 82, and draw the other
  three sides and the four corners whole

#### Scenario: The ground shows through

- **WHEN** that box has no fill and sits on a gradient
- **THEN** the pixels in the gap are the gradient's on both targets

#### Scenario: Right to left

- **WHEN** the same box is drawn right to left, its child laid out from 124 to 184
- **THEN** the gap runs from 120 to 188

#### Scenario: A gap near a corner

- **WHEN** the child starts 2 from the box's start, the radius is 12 and the padding 4
- **THEN** the gap starts at 12, and the corner is drawn whole

#### Scenario: A cutout with nothing to make way for

- **WHEN** a box whose border states `Cutout` holds no `BorderCutout`
- **THEN** realizing it throws, naming `Border.Cutout`

### Requirement: A look laid over a box keeps the box's gap

The gap SHALL be the box's to state, and a theme's look SHALL say nothing of one. `PartStyle.ApplyTo` SHALL keep the box's
`Cutout` in every border the look draws: at rest and disabled the one the box states at rest, and in a state the one the
box states in that state, or else the one at rest. A `Border` that states `Cutout` SHALL be refused where it becomes a
`ThemeBorder`.

#### Scenario: A theme's outline over a box with a gap

- **WHEN** a box whose border states `Cutout` takes a look with a border at rest and a wider one under focus
- **THEN** both borders are the look's and both leave the gap

#### Scenario: A gap that opens under focus takes the look's line

- **WHEN** a box states `Cutout` only on its focus border, and the look states a border at rest, hovered and focused
- **THEN** the focused border leaves the gap, and the other two are whole

### Requirement: A border's gap opens and closes with the state that states it

A state's border SHALL be the whole border, its gap included: a box whose resting border states no `Cutout` and whose
state's border states one SHALL draw the gap while the state is active. Between the two the gap's length SHALL glide
from nothing to whole, growing from the start of the reading direction, under the box's transition of
`StyleChannels.Size`, and SHALL be drawn at once under less motion.

#### Scenario: A gap that opens under focus

- **WHEN** a box's resting border is `new Border(1, outline) { Overlay = true }`, its `Focus` diff's border is
  `new Border(2, accent) { Overlay = true, Cutout = true }`, and its control takes the focus
- **THEN** at rest both targets draw the top side whole, and focused both draw it 2 wide in `accent` with the gap

#### Scenario: The gap only grows as it opens

- **WHEN** frames are taken through the transition
- **THEN** the undrawn length is never shorter than in the frame before, on either target, and ends at the child's
  width plus twice the padding
