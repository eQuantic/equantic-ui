# native-images Specification

## Purpose
How Photon draws an `Image`: which of its artworks it draws for the window's mode, as the web shows one of the pair,
the pixels every shell's decoder answers for a picture, and how a platform image loader counts a decoded image's bytes before it allocates them, so an image too large for an
array is refused with its size rather than decoded short.

## Requirements

### Requirement: Photon draws the artwork of the window's mode

An `Image` on Photon SHALL draw its `DarkSource` when the host's mode is dark and the image has one, and its `Source`
otherwise. The mode SHALL be read every frame, so a mode switched with the window open draws the other artwork, and
each artwork SHALL be decoded once.

#### Scenario: A dark window

- **WHEN** an `Image("ink.png", 60, 20) { DarkSource = "white.png" }` is drawn by a host in dark mode
- **THEN** the frame draws the artwork of `white.png`

#### Scenario: A light window

- **WHEN** the same image is drawn by a host in light mode
- **THEN** the frame draws the artwork of `ink.png`

#### Scenario: A mode switched with the window open

- **WHEN** the host's mode goes from light to dark and back between frames
- **THEN** the frames draw `ink.png`, `white.png` and `ink.png`, and the loader is asked for each source once

### Requirement: A decoded image's buffer is counted without overflow

The bytes of an RGBA image SHALL be counted in a type no product of two pixel counts overflows, and an image whose
bytes an array cannot hold SHALL be refused before anything is allocated, with a `NotSupportedException` that names
its width, its height and the bytes it needs. Every platform image loader SHALL ask that count before it allocates.

#### Scenario: The largest square an array holds

- **WHEN** `RgbaImage.ByteCount(23170, 23170)` is asked
- **THEN** it answers 2,147,395,600

#### Scenario: A product an int wrapped

- **WHEN** `RgbaImage.ByteCount(65536, 65537)` is asked
- **THEN** it throws a `NotSupportedException` naming 65536 × 65537 pixels and 17,180,131,328 bytes, where the count in
  `int` wrapped to 262,144

### Requirement: Every shell decodes a picture to the same pixels

Each shell with a window, Android, iOS, macOS and Windows, SHALL give its host an image loader over the platform's own decoder. The
loader SHALL answer a file's path and a `data:` address, and SHALL answer null for a source it cannot read. The pixels SHALL be
straight sRGB, eight bits a channel, whatever the file holds: an alpha, a palette, one channel of grey or sixteen bits a channel.

#### Scenario: One table on every platform

- **WHEN** the PNG, JPEG and GIF files of the shared table are loaded by the loader of Android, Apple and Windows
- **THEN** each answers the size and the colours the table states for it

#### Scenario: Sixteen bits a channel on Android

- **WHEN** a PNG of sixteen bits a channel holding the colour 16, 128, 240 is loaded on Android 9 and on Android 16
- **THEN** both answer 16, 128, 240, where the system decodes linear light on the first and the encoded colour on the second

#### Scenario: A GIF on the oldest Android

- **WHEN** a GIF is loaded on Android 8, whose decoder leaves it in its palette with no configuration stated
- **THEN** it answers the same pixels as on every other version

#### Scenario: A picture on an Android page

- **WHEN** a page with an `Image` from a file, one from a JPEG in a `data:` address and one from a GIF opens on Android
- **THEN** the screen shows the three, each at the size its layout gives it

#### Scenario: A source that is no picture

- **WHEN** Android's loader is given a path with no file, a folder, a `data:` address whose bytes are no picture, or an address on
  the network
- **THEN** it answers null, and the page keeps the picture's place

### Requirement: What a host keeps decoded is bounded

A Photon host SHALL keep no more than 100 MiB of decoded pictures and 1,000 sources once a frame is drawn, unless that frame itself
drew more, and SHALL let go of what was drawn longest ago first. It SHALL never let go of a picture the frame drew. A picture let go
SHALL be decoded again when it is drawn again. A source that could not be read SHALL be kept as such and not read again while it is kept.
A cache handed to `PhotonRealizer.Realize` without a host SHALL hold the same once its caller ends each frame with `EndFrame`.

#### Scenario: A feed longer than the budget

- **WHEN** a page of sixty pictures of four mebibytes each is scrolled to its end and back
- **THEN** no frame leaves more than 100 MiB kept, every frame draws the pictures in the window, and a frame that shows nothing new
  decodes nothing

#### Scenario: A screen that shows more than the budget

- **WHEN** forty such pictures are in the window at once, for five frames
- **THEN** each is decoded once, and what is kept is within the budget again in the frame after they are scrolled away

#### Scenario: A picture that comes in above the others

- **WHEN** a screen that shows more than the budget is scrolled up by one picture
- **THEN** one picture is decoded, and no other is

#### Scenario: A source that cannot be read

- **WHEN** ten sources nothing can read are in the window for five frames
- **THEN** each is asked for once, and scrolling past 1,200 of them leaves no more than 1,000 kept

#### Scenario: A frame drawn without a host

- **WHEN** thirty such pictures are drawn one to a frame, by a caller that ends each frame, and then the last and the first again
- **THEN** the last is not decoded again, and the first is

### Requirement: What the window does not show is not decoded

A Photon host SHALL neither decode nor draw an `Image` or an `ImagePattern` whose box no part of the window shows, under the transforms,
the clips and the blurs around it. What is drawn apart from the frame and then moved, and what the keyboard covers, SHALL be drawn whole.

#### Scenario: A long page as it opens

- **WHEN** a page of sixty pictures, three to a window, is drawn for the first time
- **THEN** three pictures are decoded

#### Scenario: A picture an inner scroll view hides

- **WHEN** a strip of ten pictures of 50 stands in a sideways scroll view of 100
- **THEN** two are decoded

#### Scenario: A blur that reaches into the window

- **WHEN** a picture stands 40 below the window in a box blurred by 20, or by 10
- **THEN** it is drawn for the first, whose blur spreads 60, and not for the second, whose blur spreads 30

#### Scenario: The copy of a carried card

- **WHEN** a card is carried whose second picture its list hides
- **THEN** the copy holds both

### Requirement: A picture is drawn the way up its file says

Each shell's image loader SHALL answer a picture turned by the orientation its file states, the mirrored ones included, and the size
it answers SHALL be the turned one. A JPEG SHALL state it in the first EXIF block before its first scan and a PNG in an `eXIf` chunk
before its data. A number outside 1 to 8, or a block that cannot be read, SHALL leave the picture as it is stored. A WebP SHALL be
drawn as it is stored. A HEIF and an AVIF SHALL be turned by what the platform says of their container, on Apple and on Android. The
width and the height of a picture the user picked SHALL be the turned ones, for the formats whose header is read.

#### Scenario: The eight orientations

- **WHEN** eight JPEGs that store the same picture in each of the eight orientations are loaded on Apple, Windows and Android
- **THEN** each loader answers the same upright picture for all of them, 24 by 16 pixels

#### Scenario: A photograph from an iPhone

- **WHEN** a HEIF whose container turns it is loaded on Apple, or on Android 9 or later
- **THEN** it is answered upright

#### Scenario: What a browser does not read

- **WHEN** a PNG with an `eXIf` chunk after its data, or a WebP with an EXIF block, states orientation 6
- **THEN** each is answered as it is stored, as Chrome and Firefox show it

#### Scenario: A picked photograph

- **WHEN** the user picks a JPEG that stores 24 by 16 pixels on their side
- **THEN** its `ImageData` says the width and the height it is shown at
