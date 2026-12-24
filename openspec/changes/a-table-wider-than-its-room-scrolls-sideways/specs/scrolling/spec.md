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

### Requirement: A box that fills a sideways view and states its least width is the wider of the two

In a `ScrollView` that scrolls sideways and whose content fills its viewport (`FillViewport`), a box that fills its width and states a `MinWidth` SHALL be as wide as the wider of the viewport and that `MinWidth`, on the web and on Photon, and a text in it SHALL wrap at that width. Whatever in the box runs past that width SHALL be reached by scrolling, and SHALL change neither the box's width nor what is beside it. What a box or a view inside cuts, and what floats over the window, SHALL leave nothing to scroll to. Photon SHALL know that width before it measures the box, and SHALL NOT measure the box with no bound, since it lays the page out in every frame it draws and a builder in the box would be told two rooms in each.

#### Scenario: A view wider than the least width

- **WHEN** a sideways view 400 wide that fills its viewport holds a box that fills its width, whose `MinWidth` is 300, around a text of sixty words
- **THEN** the box is 400 wide, the text takes several lines, and there is nothing to scroll

#### Scenario: A narrower view

- **WHEN** the same view is 200 wide
- **THEN** the box is 300 wide and scrolls by 100

#### Scenario: A column wider than it stated

- **WHEN** a table 314 wide has an automatic column whose content is 500 wide, and a last column after it
- **THEN** the table scrolls until the end of the last column

#### Scenario: A text beside an item wider than the box

- **WHEN** a sideways view 400 wide that fills its viewport holds a box that fills its width, whose `MinWidth` is 300, around a text of sixty words and an item 900 wide
- **THEN** the box is 400 wide, the text takes several lines, and the view scrolls by 500

#### Scenario: A builder beside an item that ends past the box

- **WHEN** such a view 980 wide holds a `LayoutBuilder` whose child is a stateful component, beside an item that ends 4 past the box
- **THEN** the builder is told one room, 980 wide, and its component keeps its state from frame to frame

#### Scenario: The texts of a table

- **WHEN** Photon lays out a table of five rows, each taller than the least height a row states, in a room 314 wide and in one 980 wide
- **THEN** the text of each cell is measured once
