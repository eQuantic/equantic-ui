# box-paint Specification

## ADDED Requirements

### Requirement: What a box clips has the box's corners

A box that clips SHALL show what it holds inside its border alone, and with the corners of the border's inner edge, whatever clips
itself inside it. A clip inside another SHALL be the room both leave, each corner as round as the rounder of the two is there: where
both share a corner, the larger radius, where one alone stands, its own, and where neither curve reaches, none.

#### Scenario: A picture that fills a round box

- **WHEN** an `Image` with `ImageFit.Cover` and no radius fills a box of 64 by 48 with a radius of 16 and `Clip`
- **THEN** on both targets its corners are the box's, and with a border of 4 they are of 12, inside the border

#### Scenario: Four pictures in one round box

- **WHEN** a grid of two by two pictures fills a round box with `Clip`
- **THEN** each picture is round at the corner of the box it stands in and square at its other three

#### Scenario: A viewport in the middle of a round box

- **WHEN** a clip stands inside a round one and reaches none of its corners
- **THEN** its corners are its own
