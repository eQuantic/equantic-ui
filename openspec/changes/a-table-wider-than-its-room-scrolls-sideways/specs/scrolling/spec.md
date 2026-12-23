# scrolling Delta

## ADDED Requirements

### Requirement: A sideways view is as tall as its content where its parent hugs it

A `ScrollView` that scrolls sideways and states no height, in a parent that takes its own height from its content, SHALL be as tall as its content, on the web and on Photon, whatever room is around that parent: it cannot scroll to what a shorter height would cut. Where its content fills its viewport (`FillViewport`) and is shorter once it has the viewport's width, the view SHALL be as tall as the content is then.

#### Scenario: A room shorter than the content

- **WHEN** a box that states no height holds a sideways view over content 300 tall, in a column 200 tall
- **THEN** the view and the box are 300 tall

#### Scenario: Content that wraps less in the viewport

- **WHEN** a sideways view 400 wide that fills its viewport holds a text that takes three lines at its content's own least width and one line at 400
- **THEN** the view is one line tall
