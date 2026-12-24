## ADDED Requirements

### Requirement: A scroll view's offset is where it starts

A `ScrollView` SHALL read its `Offset` when it is first drawn, clamped to what its content can scroll then, and never
again, on the web and on Photon. Built again with another `Offset`, it SHALL stay where it stands, whether or not anyone
has scrolled it, and only the reader, a component that scrolls it or a `Request` SHALL move it. When its content grows
after it was first drawn, it SHALL stay where it stands. A view that turns to the other axis is drawn for the first time
on it, showing nothing of where it stood on the one it left, and a request it honoured there is honoured. An `Offset`, or
a request's, that is negative or no finite number is 0. Where a view stands is its position's: an element the browser
reuses for another view SHALL show that one at its own start, a view of the page a navigation brings included, and one
that replaces the view's own SHALL show it where it stood. A layout's position outlives its pages, and its scroll views
SHALL stay where they stand across a navigation. On Photon a frame that measures a view more than once SHALL read what
the measure it keeps says, and no other.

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
- **THEN** it stands at 40 across and 0 down, on the web and on Photon

#### Scenario: A view that turns with a request it honoured

- **WHEN** a vertical scroll view honoured a request of version 1 for offset 200, and is built again as a horizontal one
  with an offset of 40 and the same request
- **THEN** it stands at 40 across, on the web and on Photon

#### Scenario: An element another view scrolled

- **WHEN** the reader scrolls a view to 300, and another view, which asks for nothing, is drawn in the same element
- **THEN** it stands at 0, on the web as on Photon

#### Scenario: A sidebar each page builds, and one the layout builds

- **WHEN** two pages each build a sidebar in a scroll view, the reader scrolls it to 300 on the first, and follows a link
  to the second
- **THEN** the second page's sidebar stands at 0, and one the app's layout builds around both stands at 300

#### Scenario: Another element for the same view

- **WHEN** a view opened at 80 is scrolled by the reader to 300, and the window crosses a threshold that draws it in the
  other arm of an `AdaptiveNode`
- **THEN** it stands at 300, on the web and on Photon

#### Scenario: A view measured in two rooms

- **WHEN** a `LayoutBuilder` in a box at least 500 wide, in a row 300 wide, builds a view across a room of 600 or more
  and down a narrower one, and the reader turns the wheel by 50 three times on Photon
- **THEN** it stands at 150 down

#### Scenario: A view opened past what it holds

- **WHEN** a scroll view 200 high is drawn with an offset of 300 over content 300 high, and the content then grows to 800
- **THEN** it stands at 100 in both frames, on the web and on Photon
