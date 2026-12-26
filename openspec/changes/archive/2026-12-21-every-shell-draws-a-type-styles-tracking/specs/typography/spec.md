## ADDED Requirements

### Requirement: A type style's tracking is drawn and measured on every target

A `TypeStyle`'s `Tracking` SHALL be the space after every character of a run, in dp at the style's size, and SHALL be
drawn and measured alike on every target. The web SHALL write it as `letter-spacing` in em, and every Photon shell SHALL
hand it to its platform's text engine: CoreText on Apple as the tracking attribute, DirectWrite on Windows as the layout's
character spacing, and Android's paint as letter spacing in ems. Under the person's text size it SHALL be what
`TypeStyle.ScaledTracking` answers: in the same ratio to the size, as an em is, and unchanged for a style that grows
linearly, on Android's paint too. The measurer a layout reads SHALL measure the spacing the
shell draws. A tracked run SHALL take no optional ligature on any target, however small its tracking, as
`letter-spacing` asks in CSS, so every letter is followed by the tracking, and it SHALL keep its kerning and its
contextual alternates. A shell SHALL NOT round the tracking to a pixel, which would measure and draw two different ones.
Android 16 spaces the letters of a text and not its ends, so what is laid out by itself there, a line of plain text or a
word of a rich paragraph, is one tracking narrower, measured and drawn alike.

A negative tracking takes the room after the last letter as after every other, so the letter may be wider than what is
left for it. A shell SHALL draw it whole: its raster holds the ink past the text's right edge and says how much of it
there is (`TextRaster.PadRight`). The text SHALL stay as wide as it was measured, so nothing beside it moves, and a
field's caret stands where the text ends and not where the ink does.

#### Scenario: A tracked run on a shell

- **WHEN** a run of ten characters in a 15dp style is measured and drawn at a tracking of 0 and at a tracking of 2, on
  CoreText or on DirectWrite
- **THEN** the tracked run is 20dp wider, measured and drawn, and at a type scale of 1.2 it is 24dp wider

#### Scenario: A tracked word whose face joins its letters

- **WHEN** "office" is measured in a 140dp style at a tracking of 2.5, Material 3's Body Medium at ten times its size,
  and at one of 3.5, in a face that draws its `ffi` as one ligature
- **THEN** the six letters are drawn apart, and the second word is 6dp wider than the first

#### Scenario: A tracked word of kerned pairs

- **WHEN** "AVAVAV" is measured in a 140dp style at a tracking of 0 and of 2.5, in a face that kerns its pairs
- **THEN** the tracked word is 15dp wider, and its pairs stay kerned

#### Scenario: A tracking smaller than a pixel

- **WHEN** ten characters in a 14dp style tracked at 0.25 are measured and drawn on Android 9, at any density
- **THEN** the tracking adds 2.5dp to the measure and to the raster, where a rounded one added none and up to 5

#### Scenario: The last letter of a negatively tracked text

- **WHEN** a "k" in a 17dp style tracked at -2 is drawn on CoreText or on DirectWrite, aligned to the start or to the end
- **THEN** its ink is the ink of the same letter with no tracking, and the raster less its `PadRight` is as wide as the text

#### Scenario: A tracked text laid out in the width it measured

- **WHEN** a run tracked at 2, 0.1, -0.4 or -2 is laid out again on one line, in exactly the width it measured
- **THEN** it is the same line, with no ellipsis and in a raster of the same width

#### Scenario: The caret of a field whose last letter leans

- **WHEN** the rasters of a field's text hold ink past its right edge
- **THEN** the caret stands where it does with none, at the end of the value and in the middle of it

#### Scenario: A tracking taken away

- **WHEN** a shell hands its platform no tracking
- **THEN** the tracked run measures as the untracked one, and the test that holds the shell fails
