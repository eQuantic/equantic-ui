# color-glyphs Specification

## Purpose
What Photon draws of a glyph that has colours of its own, an emoji above all, beside the letters it draws in the text's ink.

## Requirements

### Requirement: A glyph with colours of its own is drawn in them

Photon SHALL draw a glyph a color font gives colours to in those colours, on every backend, and the letters around it in the
text's ink. A cluster SHALL be drawn as the one glyph its font has for it: a skin tone, a joined sequence and a flag are one
picture each. A character that a variation selector asks in its emoji form SHALL be drawn in it. Which characters are drawn
in colour without one is the platform's answer.

#### Scenario: The six kinds of emoji

- **WHEN** a text holds `😀`, `👍🏽`, `👩‍🎤`, `🇧🇷`, `❤️` or `☀️`
- **THEN** its raster has one page of colour, as wide as one glyph, and no coverage of the ink

#### Scenario: Both themes

- **WHEN** `HH 😀` is drawn on the light theme and on the dark one
- **THEN** the letters are dark on the first and light on the second, and the solid pixels of the face are the same on both

#### Scenario: A field

- **WHEN** a `TextEntry` holds `Hi 👍🏽 ☀️`
- **THEN** it draws the pixels a `Text` of the same words draws

### Requirement: The ink gives such a glyph its opacity and no colour

A glyph with colours of its own SHALL be drawn at the opacity of the text's ink, and SHALL take none of its colour. The opacity
of a box SHALL fade it with the letters. Where a text is painted with a gradient, the gradient SHALL be painted through the
glyph's outline, as `background-clip: text` does in a browser.

#### Scenario: A red ink

- **WHEN** an emoji is drawn in a red ink and in a black one
- **THEN** the pixels are the same

#### Scenario: Half an ink

- **WHEN** an emoji is drawn over white in an ink of half its opacity
- **THEN** each pixel stands half way between the emoji's and white

#### Scenario: A gradient

- **WHEN** a text with an emoji is painted with a blue gradient
- **THEN** the emoji is a blue shape

### Requirement: The letters of a text are what they were

A letter SHALL weigh the same with an emoji on its line as without one. A wrapped text SHALL draw an emoji on the line it falls on,
and a cut one SHALL draw the emoji it still shows, with its trailing mark in the ink.

#### Scenario: A word before an emoji

- **WHEN** `Handgloves` is drawn alone and before `😀`
- **THEN** the coverage of its letters adds up to the same, within half a percent

#### Scenario: A line cut before its second emoji

- **WHEN** `😀 a sentence that does not fit in here ❤️` is cut to one line
- **THEN** there is one page of colour, at the start of the line, and the mark at its end is coverage

### Requirement: A text with no such glyph costs what it did

A text that no color font draws a part of SHALL hold its coverage and nothing more. A text that has one SHALL hold the pixels of
those glyphs in pages no larger than what they enclose, and not a second raster of the whole text.

#### Scenario: Letters, digits and signs

- **WHEN** `The quick brown fox, 1234 → ½ €` is rasterized
- **THEN** its raster has no page of colour

#### Scenario: One emoji on the first line and one on the third

- **WHEN** a paragraph of three lines is rasterized with an emoji on its first line and on its third
- **THEN** there are two pages, and none of them holds a row of the second line
