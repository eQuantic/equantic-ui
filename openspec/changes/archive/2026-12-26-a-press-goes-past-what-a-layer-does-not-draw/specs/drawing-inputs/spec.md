## MODIFIED Requirements

### Requirement: An input shape takes a press where its path is painted

A `VectorShape` with `OnPressed` SHALL call it when a press lands inside its path by its own fill rule and is released on the same shape, on the web and on Photon. A point inside the shape's bounding box and outside its path SHALL NOT press it, whatever is drawn after it in the same drawing. A shape of
the drawing that is no input SHALL take no press from one that is: it only decorates the drawing.

#### Scenario: Two triangles that split a square

- **WHEN** a 200dp drawing holds two input triangles split along the square's diagonal, the lower one drawn second, and a press lands at (40, 40)
- **THEN** the upper triangle's `OnPressed` runs, and the lower one's does not, though its box holds the point

#### Scenario: A hole by the fill rule

- **WHEN** an input shape is a square with a square inside it, both drawn in the same direction, and a press lands in the inner square
- **THEN** it presses the shape when the shape fills nonzero, and does not when `EvenOdd` is set

#### Scenario: A release on the neighbour

- **WHEN** a press begins on one input shape and is released on another shape of the same drawing
- **THEN** neither shape's `OnPressed` runs

#### Scenario: A river over a map

- **WHEN** a drawing holds two regions that are inputs and, drawn after them, a stroke that crosses both and is none, and a press lands on
  the stroke
- **THEN** the region under it is pressed
