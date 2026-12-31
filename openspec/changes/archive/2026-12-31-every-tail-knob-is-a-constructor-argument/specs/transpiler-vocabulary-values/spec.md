## MODIFIED Requirements

### Requirement: A size handed as a number is the size the node holds in the browser

A node twin SHALL normalize every size it is handed as a number through `SizeValue.from`, as C#'s implicit conversion
from a number makes it a fixed size, so that the node the browser holds has the size the node .NET holds has, and a
realizer reading it lowers the same element on both sides.

#### Scenario: A canvas sized in dp

- **WHEN** a component builds `Canvas(draw, width: 96, height: 96)`
- **THEN** the browser's node holds a fixed size of 96 by 96, and lowers to an `<svg>` with the `viewBox` and the shapes
  the server wrote, drawn at once

#### Scenario: A canvas whose initializer names its size

- **WHEN** a component builds `new Canvas(draw) { Width = 96, Height = 48 }`
- **THEN** it does not compile, since a canvas takes its size as an argument, `Canvas(draw, width: 96, height: 48)`

#### Scenario: A box style whose initializer names its size

- **WHEN** a component builds `new BoxStyle { Width = 96, Height = 48 }`
- **THEN** the browser's style holds a fixed size of 96 by 48

#### Scenario: A canvas given one size

- **WHEN** a component builds `Canvas(draw, height: 48)`
- **THEN** the browser's node holds a fixed height of 48 and fills across, as in .NET

#### Scenario: Its page hydrates

- **WHEN** a page with such a canvas is the first document, rendered by the server
- **THEN** the client's build adopts the server's markup with no difference
