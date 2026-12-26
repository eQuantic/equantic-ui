## ADDED Requirements

### Requirement: A curve is rasterized on the device pixels it covers

On Photon, an `Icon`, a `Vector` and every shape of a `Drawing` SHALL be rasterized so that a texel of the raster is one
device pixel. With nothing but the device's scale around it, the curve's box SHALL stand on whole device pixels, as a fill
does. Under a scale `Transform` the curve SHALL stand where the transform puts it, a fraction of a pixel included, each
axis at its own scale, and SHALL NOT be moved to whole pixels. A loop that scales the paint SHALL keep the centre the box
has at rest. Ink that runs past the viewBox SHALL end where the box ends. Under a scale, a shape of a `Drawing` SHALL be
rasterized no larger than the part of the artwork it reaches, and no raster SHALL be longer than 4096 device pixels
because of a scale. A curve that is turned or skewed, one larger than the largest raster, and a `Drawing` whose shapes
together pass a frame's budget of bytes, MAY be sampled from a raster made at another size.

#### Scenario: A disc under a scale near one

- **WHEN** a disc 200dp wide is drawn under a scale of 1.012 across and 0.988 down, at a whole and at a fractional place,
  on the Reference backend and on Metal
- **THEN** no pixel is further than an eighth from the coverage of the ellipse the transform makes of it

#### Scenario: A disc in a box of a fractional size

- **WHEN** a disc is drawn in a box 150.25dp wide at a device scale of 2, with no transform around it
- **THEN** no pixel is further than an eighth from the coverage of the disc that fills the box's whole pixels

#### Scenario: A map magnified

- **WHEN** a map of 400 shapes, 400dp wide at a device scale of 2, is drawn four times as large
- **THEN** each shape's raster is as large as the shape, and together they are about the map once

#### Scenario: Ink past the viewBox

- **WHEN** a drawing whose background runs past its viewBox is drawn a thousandth larger
- **THEN** the pixels at its border are covered as far as the box covers them, and no further

#### Scenario: A scale that animates

- **WHEN** a curve is drawn at another scale at every frame
- **THEN** the rasters of frames gone by are dropped past a budget of bytes, and those of the frame being drawn are kept

### Requirement: A field's text is drawn as a text is

On Photon, the text a field shows SHALL be the pixels of a `Text` of the same words and style in the same place, with a
scale `Transform` around the two and with none, and the field's caret SHALL stand where it stands with no scale around the
field. The ink a glyph has above its line box SHALL rise above the field's box as it does above a text's, and a field that
is narrower than what it holds SHALL cut it along the line only.

#### Scenario: A field scaled 1.5

- **WHEN** a field holding words set in `BodyL` is drawn under a 1.5 scale at a device scale of 2, beside a `Text` of the
  same words under the same scale
- **THEN** the two pictures cover the same pixels alike

#### Scenario: Ink above the line

- **WHEN** a field shows words whose raster holds 3dp of ink above the line box, read, edited, and edited past its width
- **THEN** the raster is drawn from 3dp above the field's box, and nothing cuts it there

#### Scenario: The caret in the middle of the text

- **WHEN** a field scaled 1.5 is pressed between two letters, and past the last one
- **THEN** the caret stands, in the field's own space, where the same press puts it unscaled
