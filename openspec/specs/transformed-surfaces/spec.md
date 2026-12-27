# transformed-surfaces Specification

## Purpose
What a press means on a surface Photon draws under a transform, where the host places what stands by
its caret, and how far a scroll view drawn under one scrolls: the same as unscaled, read in the
surface's own space.

## Requirements

### Requirement: A press on a transformed surface means what it means unscaled

A press, a drag and a release on a text field, a code surface, a spreadsheet or a canvas drawn under a
transform SHALL be read in the surface's own space: the caret, the selection, the cell, the fill
handle and the canvas's coordinates SHALL be the ones under the pointer as the surface is drawn.

#### Scenario: A field drawn twice as large

- **WHEN** a text field is drawn twice as large about its centre and pressed 50dp from its drawn left
  edge
- **THEN** the caret lands where a press 25dp from the left edge of the same field drawn unscaled
  puts it

#### Scenario: A code surface drawn twice as large

- **WHEN** a code surface drawn twice as large is pressed at the drawn middle of line 1, column 4
- **THEN** the caret is at line 1, column 4

#### Scenario: A sheet turned a quarter

- **WHEN** a square sheet is turned 90° about its centre and pressed where the middle of row 2,
  column 1 is drawn
- **THEN** the selected cell is row 2, column 1

#### Scenario: The fill handle

- **WHEN** a sheet drawn twice as large is pressed at the drawn bottom-right corner of its selected
  cell
- **THEN** a fill drag begins

#### Scenario: A canvas drawn twice as large

- **WHEN** a canvas drawn twice as large is pressed 60 and 80 from its drawn corner
- **THEN** it hears the pointer at 30, 40

### Requirement: What a code surface offers takes the pointer in its own shape

What a code surface offers at its caret SHALL take the pointer where it is drawn, and under a
transform SHALL be tested against its own shape, as the surface is: a point in the box around a turned
list and outside the list SHALL be the code's.

#### Scenario: A turned list

- **WHEN** a code editor turned 30° about its centre shows its completion list, and the pointer stands
  in a corner of the box around the list where the code is drawn
- **THEN** the pointer is the code's beam, and a press there moves the caret

### Requirement: The candidate window opens by the caret as drawn

The anchor the host gives the platform's input method (`PhotonHost.CaretRect`) SHALL be the caret as
it is drawn, under any transform around the field or the code surface.

#### Scenario: A field drawn twice as large

- **WHEN** a field drawn twice as large holds its caret after its third character, each 8dp wide
- **THEN** the anchor stands 48 from the field's drawn left edge, and is 4 wide

### Requirement: A scroll view drawn under a transform reveals as far as it would unscaled

A reveal, the scroll that brings a control Tab reached or a caret the keyboard moved into view, SHALL
measure the control or the caret, the viewport and its margins in the scroll view's own space.

#### Scenario: A control Tab reached

- **WHEN** a scroll view 100dp tall over ten 40dp controls is drawn twice as large, and Tab reaches
  the sixth control
- **THEN** it scrolls exactly as far as the same scroll view drawn unscaled

#### Scenario: A caret the keyboard moved

- **WHEN** a code editor whose view is 100dp tall is drawn twice as large, and its caret goes twenty
  lines down
- **THEN** its view scrolls exactly as far as the same editor's drawn unscaled

#### Scenario: Turned

- **WHEN** the same scroll view and the same editor are turned 45°
- **THEN** each scrolls exactly as far as it does unturned

### Requirement: A captured gesture is read in the surface's own space

On Photon, a gesture captured on a surface drawn under a transform SHALL read every point from press
to release in the space the surface was laid out in, through the transform the press found, held for
the whole gesture: a drag's travel, its normalized value, its paint offset and its release, a dismiss's
threshold, and a pan's positions, scroll offset and fling speed.

On the web, a drag and a dismiss SHALL read every point from press to release in the space their
offset moves in, the surface's parent's, through the inverse of the transforms of the surface's
ancestors as the press finds them, held for the whole gesture: the travel, the value reported, the
offset written and a dismiss's threshold. The surface's own transform SHALL stay out of that space, as
Photon paints a drag's offset outside its child's transform, and the slop SHALL stay a distance on the
screen.

#### Scenario: A drag drawn twice as large

- **WHEN** a horizontal `Draggable` is drawn at a scale of 2 and the pointer moves 40 on the screen
- **THEN** its paint offset is 20 of its own space, drawn 40 away, and a release reports 20

#### Scenario: A normalized drag drawn twice as large

- **WHEN** the same `Draggable` is `Normalized`, on a surface 200 wide
- **THEN** a release reports 0.1, and its paint offset is 20

#### Scenario: A drag turned a quarter

- **WHEN** a horizontal `Draggable` is turned 90° and the pointer moves 40 down the screen, along its drawn track
- **THEN** its paint offset is 40, and a release reports 40

#### Scenario: A drag that follows the finger

- **WHEN** the drag drawn twice as large moves on to 80 on the screen
- **THEN** its paint offset is 40, measured against where the gesture started

#### Scenario: The slop stays the finger's

- **WHEN** a drag is drawn at a scale of 2 or of 0.25, and the pointer moves 16 on the screen, or 8
- **THEN** 16 arms it and 8 does not, past the same slop of 12 on the screen

#### Scenario: A dismiss drawn twice as large

- **WHEN** a `DragDismiss` is drawn at a scale of 2 and released just past its threshold on the screen
- **THEN** it does not dismiss, having travelled half of that in its own space

#### Scenario: A pan

- **WHEN** a vertical `ScrollView` drawn at a scale of 2 is panned 40 on the screen, or one turned 90° is panned 40 sideways
- **THEN** its offset is 20, or 40

#### Scenario: A flick

- **WHEN** the same gesture in the view's own space is flicked at a scale of 1 and of 2
- **THEN** both land at the same offset

#### Scenario: A surface turned by its own transform

- **WHEN** a horizontal `Draggable` whose child is turned 90° by its own transform is dragged 40 sideways on Photon
- **THEN** its paint offset is 40, along the axis around the child, and a normalized one over a child 200 wide reports 0.2

#### Scenario: A drag on the web under a turned ancestor

- **WHEN** a horizontal `Draggable` inside a box turned 90° is dragged 40px down the screen in Chromium
- **THEN** its `translate` is 40px, it is drawn 40px down the screen, and a release reports 40, where it heard nothing

#### Scenario: A drag on the web under a scaled parent

- **WHEN** a horizontal `Draggable` inside a parent at `scale(2)` is dragged 40px sideways in Chromium
- **THEN** its `translate` is 20px, it is drawn 40px away, under the finger, and a release reports 20, where it was drawn 80 away and reported 40

#### Scenario: The slop on the web stays the finger's

- **WHEN** the same `Draggable` under `scale(2)` is moved 8px on the screen, and then 16px
- **THEN** 8 arms nothing, and 16 arms it with a `translate` of 8px

#### Scenario: A dismiss on the web under a scaled parent

- **WHEN** a `DragDismiss` with a threshold of 96 inside a parent at `scale(2)` is dragged 120px down the screen in Chromium and released
- **THEN** it is drawn 120px away, under the finger, and stays, having travelled 60 of its own, where it was drawn 240 away and dismissed

### Requirement: A text drawn under a scale is as sharp as the text set at that size

On Photon, a `Text` and the runs of a rich text drawn under a scale `Transform` SHALL be rasterized at the scale they
are drawn at, the device scale times every scale the transforms around them add, and drawn at their size in dp, so that
a texel of the raster maps to one device pixel, as Skia and the browser rasterize a glyph at the scale it is drawn at.
With no scale around a text, its raster SHALL be the one made at the device scale. The scale MAY be snapped to a step
and capped, so that a text whose scale animates is not rasterized at every frame and a zoom does not grow a texture
without bound.

#### Scenario: A title scaled 1.5

- **WHEN** words set at 20dp are drawn under a 1.5 scale, and the same words are set at 30dp, at a device scale of 2,
  on the Reference backend and on Metal
- **THEN** the two pictures cover the same pixels alike, where a raster made at the device scale and magnified differs by
  a mean of about 20 of 255 and repeats its edge pixels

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
