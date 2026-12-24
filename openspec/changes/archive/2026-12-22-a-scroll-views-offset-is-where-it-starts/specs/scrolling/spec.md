## ADDED Requirements

### Requirement: A scroll view's offset is where it starts

A `ScrollView` SHALL read its `Offset` when it is first drawn, clamped to what its content can scroll then, and never
again, on the web and on Photon. Built again with another `Offset`, it SHALL stay where it stands, whether or not anyone
has scrolled it, and only the reader, a component that scrolls it or a `Request` SHALL move it. When its content grows
after it was first drawn, it SHALL stay where it stands. A view that turns to the other axis is drawn for the first time
on it, and an `Offset` that is negative or no number is 0.

#### Scenario: A view built again with another offset

- **WHEN** a scroll view 200 high over content 800 high is drawn at an offset of 0, and built again with an offset of 500
  with nobody scrolling in between
- **THEN** it stands at 0, on the web and on Photon

#### Scenario: A view the reader scrolled, built again with an offset

- **WHEN** a scroll view is drawn at an offset of 0, the reader scrolls it to 300, and it is built again with an offset of
  500
- **THEN** it stands at 300, on the web and on Photon

#### Scenario: A view that turns

- **WHEN** a vertical scroll view drawn at an offset of 300 is built again as a horizontal one with an offset of 40
- **THEN** it stands at 40 across, on the web and on Photon

#### Scenario: A view opened past what it holds

- **WHEN** a scroll view 200 high is drawn with an offset of 300 over content 300 high, and the content then grows to 800
- **THEN** it stands at 100 in both frames, on the web and on Photon
