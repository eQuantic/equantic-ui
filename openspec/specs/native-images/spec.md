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
