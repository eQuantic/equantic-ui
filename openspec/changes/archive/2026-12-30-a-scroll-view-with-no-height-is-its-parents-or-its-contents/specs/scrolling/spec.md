## ADDED Requirements

### Requirement: A scroll view that states no height is its parent's or its content's

A scroll view that states no height SHALL be as tall as its parent decides, where the parent decides a height for it, and
otherwise as its content, and never taller than the room it has, on the web, as the server writes the page and hydrated,
and on Photon. A line that stretches it across, a `Flexible`, a box, and a stack that holds it between a top and a bottom
SHALL decide one. An item of a column, an item of a row that does not stretch it and a layer of a stack SHALL be as tall as
its content, up to the column, the row or the stack, and SHALL stand where the parent aligns it. What the room does not show
SHALL be reached by scrolling. A component that builds the view, and a value for a subtree around it, SHALL change nothing.
In a column of a page that scrolls there is no room to stop at, so the view SHALL be as tall as its content and scroll
nothing.

`ListView`, `GridView` and `CustomScrollView` SHALL follow the same rule, and one that states no height SHALL build no more
than its room shows and its cache extent.

#### Scenario: Short content in a column

- **WHEN** a column 160 tall holds a scroll view over content 20 tall, and then a box 20 tall
- **THEN** the view is 20 tall, the box stands at 20, and the view has nothing to scroll

#### Scenario: Tall content in a column

- **WHEN** the same column holds the view over content 300 tall
- **THEN** the view is 140 tall, the box stands at 140, and the view scrolls by 160

#### Scenario: The rest of a column

- **WHEN** a column 160 tall holds a box 40 tall, a `Flexible` around a scroll view over content 20 tall, and a box 20 tall
- **THEN** the view is 100 tall

#### Scenario: Between two edges of a stack

- **WHEN** a stack 160 tall holds a scroll view at `top: 12, bottom: 18` over content 20 tall, written there or built by a
  component
- **THEN** the view is 130 tall

#### Scenario: A layer of a stack

- **WHEN** a stack 160 tall aligned at its centre holds a scroll view over content 20 tall
- **THEN** the view is 20 tall and stands at 70, and over content 300 tall it is 160 tall and scrolls

#### Scenario: A share of a row that centres

- **WHEN** a row 160 tall that centres its children holds a `Flexible` around a scroll view over content 300 tall
- **THEN** the view is 160 tall and scrolls by 140

#### Scenario: A list with no height

- **WHEN** a column 160 tall holds a `ListView` of a thousand rows of 40, and then a box 20 tall
- **THEN** the list is 140 tall and builds fewer than 30 rows, in the server's HTML, hydrated and on Photon, and a list of
  two rows there is 80 tall

#### Scenario: A column that scrolls with the page

- **WHEN** a scroll view holds a column that holds a second scroll view over content 300 tall
- **THEN** the second view is 300 tall and has nothing to scroll
