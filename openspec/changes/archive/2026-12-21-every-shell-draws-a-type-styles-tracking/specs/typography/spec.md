## ADDED Requirements

### Requirement: A type style's tracking is drawn and measured on every target

A `TypeStyle`'s `Tracking` SHALL be the space after every character of a run, in dp at the style's size, and SHALL be
drawn and measured alike on every target. The web SHALL write it as `letter-spacing` in em, and every Photon shell SHALL
hand it to its platform's text engine: CoreText on Apple as the tracking attribute, DirectWrite on Windows as the layout's
character spacing, and Android's paint as letter spacing in ems. Under a type scale it SHALL grow with the size in the
same ratio (`TypeStyle.ScaledTracking`), as an em does, and the measurer a layout reads SHALL measure the spacing the
shell draws. A tracked run SHALL take no optional ligature, as `letter-spacing` asks in CSS, so every letter is followed
by the tracking.

#### Scenario: A tracked run on a shell

- **WHEN** a run of ten characters in a 15dp style is measured and drawn at a tracking of 0 and at a tracking of 2, on
  CoreText or on DirectWrite
- **THEN** the tracked run is 20dp wider, measured and drawn, and at a type scale of 1.2 it is 24dp wider

#### Scenario: A tracked word whose face joins its letters

- **WHEN** "office" is measured at a tracking of 2 in a face that draws its `ffi` as one ligature
- **THEN** the six letters are drawn apart, and the word is 12dp wider, within 1dp for the letters' own advances

#### Scenario: A tracking taken away

- **WHEN** a shell hands its platform no tracking
- **THEN** the tracked run measures as the untracked one, and the test that holds the shell fails
