# native-images Specification

## Purpose
How Photon draws an `Image`: which of its artworks it draws for the window's mode, as the web shows one of the pair,
and how a platform image loader counts a decoded image's bytes before it allocates them, so an image too large for an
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
