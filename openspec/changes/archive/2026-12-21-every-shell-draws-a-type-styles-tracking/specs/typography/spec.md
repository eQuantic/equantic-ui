## ADDED Requirements

### Requirement: A type style's tracking is drawn and measured on every target

A `TypeStyle`'s `Tracking` SHALL be the space after every character of a run, in dp at the style's size, and SHALL be
drawn and measured alike on every target. The web SHALL write it as `letter-spacing` in em, and every Photon shell SHALL
hand it to its platform's text engine: CoreText on Apple as the tracking attribute, DirectWrite on Windows as the layout's
character spacing, and Android's paint as letter spacing in ems. Under a type scale it SHALL grow with the size in the
same ratio (`TypeStyle.ScaledTracking`), as an em does, and the measurer a layout reads SHALL measure the spacing the
shell draws. A tracked run SHALL take no optional ligature on any target, however small its tracking, as
`letter-spacing` asks in CSS, so every letter is followed by the tracking, and it SHALL keep its kerning and its
contextual alternates. A shell SHALL NOT round the tracking to a pixel, which would measure and draw two different ones.
Android 16 spaces the letters of a line and not its ends, so a line there is one tracking narrower, measured and drawn
alike.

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

#### Scenario: A tracking taken away

- **WHEN** a shell hands its platform no tracking
- **THEN** the tracked run measures as the untracked one, and the test that holds the shell fails
