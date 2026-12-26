# icon-sizes Specification

## Purpose
An icon, a spinner and the icons of a box are drawn at the size their design states, on every target. The sizes of a design
system are values of its theme, never a rule of the vocabulary, and the vocabulary refuses only what is no size.

## Requirements

### Requirement: An icon is drawn at the size it is given

An `Icon`, a `Spinner` and a box's `Content.IconSize` SHALL take any finite size above zero, in dp, and every target
that draws them SHALL draw them at that size.

#### Scenario: Eighteen beside twenty, on the web

- **WHEN** a page draws `Icon(Icons.Search, 18)`, `Icon(Icons.Search, 20)` and `Icon(Icons.Search, 40)`
- **THEN** each is an `svg` 18, 20 and 40 pixels wide and high, on the server and in the browser

#### Scenario: Eighteen beside twenty, on Photon

- **WHEN** Photon draws the same three icons with a rasterizer, at a render scale of 1 and of 2
- **THEN** each glyph is rasterized on 18, 20 and 40 pixels a side at 1, and on 36, 40 and 80 at 2, and drawn on
  exactly those pixels

#### Scenario: A size is rasterized once

- **WHEN** two icons of the same glyph and size are drawn, and a third of another size
- **THEN** the glyph is rasterized twice, once for each size

#### Scenario: A spinner of eighteen

- **WHEN** a page draws `Spinner(18)`
- **THEN** it is 18 dp wide and high on every target that draws it, its bars scaled with it

### Requirement: What is no size is refused, in the same words everywhere

An icon's size that is zero, negative, `NaN` or infinite SHALL be refused when the `Icon`, the `Spinner` or the
`ContentStyle` is built, in C# and in the browser alike, with an `ArgumentOutOfRangeException` that names the argument
and holds the size, and says `An icon's size is a finite number of dp above zero.` A `Vector` SHALL refuse a size that is
no size, and a height that is negative, `NaN` or infinite, the same way on both sides.

#### Scenario: Zero

- **WHEN** code builds `new Icon(Icons.Search, 0)`, `new Spinner(0)` or `new ContentStyle { IconSize = 0 }`
- **THEN** each throws, saying "An icon's size is a finite number of dp above zero." and that the actual value was 0

#### Scenario: The browser's spinner

- **WHEN** the runtime's `Spinner` is built with `-1`
- **THEN** it throws the same message naming -1

#### Scenario: A vector of no size

- **WHEN** code builds `new Vector(Icons.Search, float.NaN)`
- **THEN** it throws in C# and in the browser alike, where both built it

### Requirement: Material's icons are 18 dp where Material states 18

`MaterialTheme` SHALL state 18 dp for the icon of its common button, for a chip's icon and its remove glyph, and for
its segmented slot's glyphs, and `PhotonTheme` SHALL state its own four sizes as before.

#### Scenario: A Material button with a leading icon

- **WHEN** a `Button` with a leading `Icon` that names no size is drawn under `MaterialTheme`
- **THEN** the icon is 18 by 18, and 20 by 20 under `PhotonTheme`
