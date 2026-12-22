## ADDED Requirements

### Requirement: A message draws a colour, and a gradient over its own colour

An email SHALL draw a box's brush through `IBrushVisitor`. A solid SHALL be the cell's `background-color`, as before. A
gradient SHALL be written twice on the cell: as `background-color`, the mean colour of the gradient over its stops,
and over it as a `background-image` holding the gradient's `Sampled` stops in the function's plain form, with no
interpolation method. A layered brush SHALL write its lowest solid or gradient's colour and its topmost gradient.
A pattern SHALL write nothing, and SHALL stand in the email's baseline with the issue that decides it.

#### Scenario: A gradient in a client that draws one

- **WHEN** a box with `Background = Brush.Linear(GradientDirection.ToRight, black, white)` is rendered to a message
- **THEN** its cell carries a `background-color` of the mid grey and a `background-image` of `linear-gradient(to right, …)` with
  the two stops

#### Scenario: A space the client need not know

- **WHEN** the gradient names `Oklch`
- **THEN** the message's gradient holds sRGB stops and no `in oklch`

#### Scenario: A grid

- **WHEN** a box with `Background = new GridPattern(56, line)` is rendered to a message
- **THEN** its cell carries no background, and the render does not throw
