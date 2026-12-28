# image-layout Specification

## Purpose
What box a picture takes on every target: the width its layout gives it and the height its aspect asks, the same in the
browser and on Photon, and what is refused when neither its size nor its source says enough.

## Requirements

### Requirement: An image's box follows from its two sizes and its aspect

`Image` SHALL take a `SizeValue` for its width and for its height, each a number of dp, `SizeValue.Fill`,
`SizeValue.WindowMinus` or left out (`SizeValue.Hug`, the default), and an `aspectRatio`, width over height,
0 when not declared. Its aspect SHALL be the declared ratio, or else its source's own. On every target: with
both sizes given the box SHALL be those; with one given the other SHALL be that size over or times the
aspect; with both left out the box SHALL be the source's own size in dp, its height its width over the
aspect. A fill on an axis its parent does not bound SHALL be derived as an axis left out is, and SHALL be 0
where no aspect is known. `Fit`, `FocalPoint` and `Zoom` SHALL draw the picture in that box as they did. A
fixed size below zero or not finite, and an `aspectRatio` below zero or not finite, SHALL throw
`ArgumentOutOfRangeException` where they are written. A number SHALL convert to a size, so a call written
with two numbers compiles and draws the box it drew.

#### Scenario: A photograph at the width of its column, at its design's proportions

- **WHEN** `Image(source, SizeValue.Fill, aspectRatio: 4f / 5)` stands in a column 600 dp wide, its source a
  picture of 1080 by 1447
- **THEN** its box is 600 by 750 on the web and on Photon, and the picture covers it

#### Scenario: A logo at a height, as wide as its file makes it

- **WHEN** `Image(new ImageSource("/brand/logo.svg", 132, 35), height: 28)` is laid out
- **THEN** its box is 105.6 by 28

#### Scenario: Both sizes given

- **WHEN** `Image("/a.png", 320, 200, ImageFit.Contain, "label")` is laid out
- **THEN** its box is 320 by 200, whatever the file's aspect, as before this change

#### Scenario: A fill on both axes

- **WHEN** `Image(source, SizeValue.Fill, SizeValue.Fill)` stands in a box of 600 by 400
- **THEN** its box is 600 by 400

#### Scenario: A fill on both axes where the height has nothing to fill

- **WHEN** the same image, its source 1200 by 900, stands in a column 600 wide that takes its height from
  its content
- **THEN** its box is 600 by 450

#### Scenario: A cap around a filling image

- **WHEN** `Image(source, SizeValue.Fill, aspectRatio: 4f / 5)` stands in a box 600 wide whose `MaxHeight`
  is 300
- **THEN** the image's box is 600 by 750 and the box around it is 300 tall, on both targets

#### Scenario: Neither size given

- **WHEN** `Image(new ImageSource("/a.png", 240, 160))` is laid out
- **THEN** its box is 240 by 160

### Requirement: A picture's own size travels with its source

`ImageSource` SHALL hold where a picture is (`Location`) and the size its file states for it as it is
displayed (`Width`, `Height`, 0 when not known), and SHALL answer its `Aspect`, width over height, or 0. A
`string` SHALL convert to an `ImageSource` that states no size, and a null `string` to a null source.
`Image.Source` and `Image.DarkSource` SHALL be `ImageSource`s, and the runtime's twin SHALL hold the same
members, so a source's size reaches the server's render, the browser's module and Photon as a value of the
app's own code.

#### Scenario: A string is still a source

- **WHEN** an app writes `Image("/images/hero.jpg", 640, 360, label: "The team")`
- **THEN** it compiles, and `Source.Location` is `/images/hero.jpg` with no size stated

#### Scenario: A null dark source

- **WHEN** a `string?` that is null is handed to `darkSource`
- **THEN** `DarkSource` is null, on the server and in the browser

#### Scenario: A source that states its size

- **WHEN** an app writes `new ImageSource(photo.Url, 1200, 900)`
- **THEN** its `Aspect` is 1.3333334, in C# and in the twin

### Requirement: An image that needs an aspect or a size nobody states is refused where it is built

`Image`'s constructor SHALL throw `ArgumentException` naming `aspectRatio` when an axis is left out and
neither a declared ratio nor the source states an aspect, and naming `width` when both axes are left out
and the source states no size. The message SHALL name the source's location and say what to write. The
runtime's twin SHALL throw the same exception with the same words, so a page refuses in the browser what it
refuses on the server.

#### Scenario: A fill with no aspect

- **WHEN** `new Image(photo.Url, SizeValue.Fill)` is built, `photo.Url` being `/uploads/7.jpg`
- **THEN** an `ArgumentException` naming `aspectRatio` and `/uploads/7.jpg` is thrown, in C# and in the twin

#### Scenario: No size at all

- **WHEN** `new Image("/a.png")` is built
- **THEN** an `ArgumentException` naming `width` and `/a.png` is thrown

#### Scenario: A declared aspect is enough

- **WHEN** `new Image(photo.Url, SizeValue.Fill, aspectRatio: 4f / 3)` is built
- **THEN** nothing is thrown

### Requirement: The web writes an image's box before its file arrives

The web realizer and the runtime's lowering SHALL write the same declarations for an image, from which the
browser lays its box out before the file is read and does not move it when the file arrives, whatever the
file's own aspect. Every image SHALL be a block. With both sizes given it SHALL write the width and the
height, and, when one of them is not a number, `aspect-ratio` if an aspect is known and `contain: size` if
none is. With one size given as a number and the other left out, and with both left out, it SHALL write
both in px, the derived one computed. With one size given as a fill or as the window less an inset and the
other left out, it SHALL write the given size, `fit-content` on the other axis, and `aspect-ratio`. With the
height a fill and the width left out it SHALL also write `contain: size`, and `contain-intrinsic-size` at the
source's width and that width over the aspect where the source states a size, so that the box takes nothing from
the file where its parent states no height. The
ratio SHALL be written as a bare number and never with `auto`, and no `width` or `height` attribute SHALL
be written. An axis that fills SHALL write `min-width: 0` or `min-height: 0`. An image on a line SHALL write
`flex-shrink: 0` when its size ALONG the line is stated (a number, given or computed, or the window less an inset)
or is derived by the ratio (`fit-content`), and SHALL NOT write it for a size across the line; where no line is known it SHALL write it
when either size is a number, as a box does. The frame of a zoomed picture SHALL carry the box's declarations
and the corner radius, and both artworks of a dark pair SHALL carry the same ones.

#### Scenario: A width taken from the window, on a line

- **WHEN** `Image(source, SizeValue.WindowMinus(300))` stands beside a 200 wide sibling in a row of 600, in a window 1000 wide
- **THEN** it is 700 wide before its file arrives and after, on the web as on Photon

#### Scenario: A pair of artworks

- **WHEN** an image with a `darkSource` is served under either mode, decided by the system or forced on the page
- **THEN** exactly one of the two artworks is shown, the mode's own

#### Scenario: A filling photograph

- **WHEN** `Image(source, SizeValue.Fill, aspectRatio: 4f / 5)` is lowered
- **THEN** its `<img>` writes `display: block`, `width: 100%`, `height: fit-content`, `aspect-ratio: 0.8`,
  `min-width: 0` and `object-fit: cover`, the C# lowering and the runtime's writing the same atomic classes

#### Scenario: Nothing moves when the file arrives

- **WHEN** that image stands in a column, in a row beside a sibling of a fixed width, in a cell of a grid
  and in a scroll view, in Chromium and in Firefox, and its file, of another aspect, arrives late
- **THEN** its box and its parent's are the same before and after the file arrives

#### Scenario: A line that stretches does not stretch the picture

- **WHEN** that image stands in a row whose cross alignment is `Stretch`, beside a sibling 900 tall, its
  share of the row 400 wide
- **THEN** its box is 400 by 500 on the web and on Photon

#### Scenario: A height that fills a column of content height

- **WHEN** `Image(new ImageSource("/a.png", 1200, 900), height: SizeValue.Fill, aspectRatio: 4f / 5)` stands in a
  column that takes its height from its content, and its file arrives late
- **THEN** its box is 1200 by 1500 before and after, on the web and on Photon

#### Scenario: The same height where it is known

- **WHEN** that image stands in a row 400 tall
- **THEN** its box is 320 by 400, the aspect deciding the width

#### Scenario: An aspect and no size, where nothing states the height

- **WHEN** `Image("/a.png", height: SizeValue.Fill, aspectRatio: 4f / 5)` stands in a column that takes its height
  from its content
- **THEN** its box has no extent, on the web and on Photon, before and after its file arrives

#### Scenario: A logo in a column

- **WHEN** `Image(new ImageSource("/brand/logo.svg", 132, 35), height: 35)` stands in a column 600 wide,
  whose cross alignment is the default
- **THEN** it writes `width: 132px` and `height: 35px`, and its box is 132 by 35 on both targets

#### Scenario: A zoomed filling photograph

- **WHEN** `Image(source, SizeValue.Fill, aspectRatio: 4f / 5, zoom: 1.5f)` is lowered
- **THEN** a block frame writes `width: 100%`, `height: fit-content`, `aspect-ratio: 0.8` and
  `overflow: hidden`, and the picture inside writes `width: 100%`, `height: 100%` and its scale

#### Scenario: An image of two numbers

- **WHEN** `Image("/a.png", 320, 200)` is lowered
- **THEN** it writes what it wrote before this change, and `display: block` and `flex-shrink: 0`, on a row,
  on a column and with no line known

#### Scenario: A filling photograph of a stated height in a row

- **WHEN** `Image(source, SizeValue.Fill, 200)` stands in a row 600 wide beside a sibling of a fixed 200
- **THEN** its box is 400 by 200, on the web and on Photon, and the row does not overflow

#### Scenario: A picture that fills a column beside a stated width

- **WHEN** `Image(source, 200, SizeValue.Fill)` stands in a column 600 tall beside a sibling of a fixed 200
- **THEN** its box is 200 by 400, on the web and on Photon

#### Scenario: A zoomed picture's frame in a short column

- **WHEN** `Image(source, SizeValue.Fill, aspectRatio: 4f / 5, zoom: 1.5f)` stands in a column 600 wide and 400
  tall beside a sibling of a fixed 100
- **THEN** its frame is 600 by 750, as Photon measures it

#### Scenario: A fixed image in a row that overflows

- **WHEN** an image of 200 by 100 stands in a row 300 wide beside a sibling of a fixed 200
- **THEN** its box is 200 by 100 before and after its file arrives, on the web as on Photon

### Requirement: Photon measures an image in the room it is given

Photon's measure SHALL resolve each size an image gives as it resolves a canvas's (a number, the room on an
axis its parent bounds, the window less an inset) and SHALL derive the rest by the rule of the box, without
reading or decoding the file. An image SHALL declare a fill on an axis that fills and a fixed size on every
other, so a line never stretches an axis its aspect decides. On a line that overflows it SHALL give room back
only where it fills the line's axis, whatever its other size says, along a row and down a column alike. Its minimum width SHALL be its width when that
is a number or the window less an inset, 0 when it fills, and its derived width otherwise. Its paint SHALL fit the decoded picture into
the measured box as before.

#### Scenario: A fill beside a fixed sibling

- **WHEN** `Image(source, SizeValue.Fill, aspectRatio: 4f / 5)` stands in a row 600 wide beside a box of a
  fixed 200
- **THEN** its bounds are 400 by 500, and no loader was asked for the source during the measure

#### Scenario: A stretching column and a height alone

- **WHEN** `Image(new ImageSource("logo.png", 132, 35), height: 35)` stands in a column 600 wide whose cross
  alignment is `Stretch`
- **THEN** its bounds are 132 by 35

#### Scenario: A source no loader can read

- **WHEN** a filling image whose aspect is declared is drawn by a host with no image loader
- **THEN** the placeholder is drawn in the box the aspect gave

### Requirement: A dark artwork is drawn in the light one's box

An image with a `DarkSource` SHALL have one box in both modes: the one its sizes and its aspect give, the
aspect being the declared ratio or else the light source's own. The dark artwork SHALL be fitted into that
box by the same `Fit`. Where the box derives an axis from the sources' own aspects, both state one and the
two differ by more than one part in a hundred, the constructor and the twin's SHALL throw
`ArgumentException` naming `darkSource` and both sizes. With a declared ratio, or both sizes given, nothing
SHALL be compared.

#### Scenario: A wordmark and its white pair

- **WHEN** `Image(new ImageSource("/brand/mark.svg", 180, 40), height: 20, darkSource: new ImageSource("/brand/mark-white.svg", 180, 40))`
  is drawn in each mode
- **THEN** its box is 90 by 20 in both, and the web writes the same sizes on both `<img>`

#### Scenario: A pair of two shapes

- **WHEN** the dark source states 180 by 60 and nothing declares a ratio
- **THEN** an `ArgumentException` names `darkSource`, 180 by 40 and 180 by 60

#### Scenario: The author's box

- **WHEN** the same pair is built with `aspectRatio: 4.5f`, or with both sizes given
- **THEN** nothing is thrown, and each artwork is fitted into the one box
