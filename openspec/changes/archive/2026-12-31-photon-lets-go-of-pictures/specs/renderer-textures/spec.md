# renderer-textures Specification

## ADDED Requirements

### Requirement: What left the screen is bounded in bytes

The shared renderer SHALL release, as a frame starts, the rasters the frame before it did not draw, the longest undrawn first, until
those it keeps hold no more than 32 MiB. It SHALL never release for this one that the frame before it drew.

#### Scenario: Photographs flung past

- **WHEN** twenty rasters of four mebibytes are drawn one a frame, beside one drawn in every frame, and two frames more draw that one alone
- **THEN** the renderer holds it and the last eight, drawing one of the eight again uploads nothing, and the first of the twenty is uploaded
  a second time when it is drawn again
