## ADDED Requirements

### Requirement: A box measured in a scroll view moves nothing

On the web, measuring the room of a `LayoutBuilder` or of a custom layout SHALL leave every scroller around its box where it stands, on
both axes and whichever way the page reads, the page's own scroll included, as on Photon. It SHALL hold as a build is written and as the
box is resized, and no scroll view SHALL report a scroll for it. A box whose room changed SHALL still be built for the new one. A press that
goes down on a control SHALL reach it although the field it takes the focus from builds the page between its going down and its coming up.

#### Scenario: A form built again near its end

- **WHEN** a view 644 high at the end of a form holds a `LayoutBuilder` 332.4 high above what is on screen, and a control near the end builds
  the form again
- **THEN** the view stands where it stood, in Chromium, Firefox and WebKit, and reports no scroll

#### Scenario: A view inside another one

- **WHEN** the form is in a view inside another one, both at their ends
- **THEN** both stand where they stood

#### Scenario: A view that scrolls sideways

- **WHEN** a sideways view holds a builder 500 wide before what is on screen, and is built again at its end, in a page that reads from the
  left and in one that reads from the right
- **THEN** it stands where it stood, and so does a view around it that scrolls down

#### Scenario: The page itself

- **WHEN** the form is in no view, and the page is scrolled to its end, or near it with the builder in sight
- **THEN** the page stands where it stood

#### Scenario: A custom layout

- **WHEN** what stands before the control is a `CustomMultiChildLayout` that takes the height of its one child
- **THEN** the view stands where it stood

#### Scenario: The first press after typing

- **WHEN** a reader types in a field near the end, whose loss of the focus builds the form, and presses a control once
- **THEN** the control is pressed

#### Scenario: Another room

- **WHEN** the form at its end goes from 375 to 360 wide
- **THEN** the builder is told 360, and the view stands where it stood
