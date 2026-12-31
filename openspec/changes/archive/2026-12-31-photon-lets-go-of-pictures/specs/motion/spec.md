# motion Specification

## ADDED Requirements

### Requirement: What fades out on Photon is what was last drawn of it

A layer that leaves with a motion SHALL be drawn, until it is gone, with the texts, the icons and the pictures of the last frame that
drew it, whatever the page draws meanwhile.

#### Scenario: The page draws a picture less as a layer leaves

- **WHEN** a page of two pictures, and a third in a `Presence`, loses its first picture in the frame the layer leaves in
- **THEN** each frame of the exit draws the page's second picture and the layer's own
