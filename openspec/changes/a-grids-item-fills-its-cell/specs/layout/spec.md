## ADDED Requirements

### Requirement: A grid's item fills its cell

A `Grid`'s item that states no width SHALL be as wide as the columns it spans, the gaps between them included, and one that
states no height SHALL be as tall as its row, whose height is its tallest item's, on the web and on Photon. An item that states
a size SHALL keep it, and one with a greatest size or an aspect SHALL be as large as those let it. The stretch SHALL reach
through what takes its child's size, a component, a `Hoverable`, a `Pressable` and a `Link` among them, and a child that fills
the height of an item that states none SHALL be as tall as the row lets it, though the item is its row's tallest. In a row taller
than what it holds, a `Hoverable`, a `Pressable` or a `Link` SHALL give it the row's height on Photon, and in a browser it gives
it the width alone until #2714. The rows of a `Navigable` in a cell taller than they are SHALL keep their heights.

#### Scenario: A box with no size beside a taller item

- **WHEN** a grid 240 wide of two flexible columns holds an item 100 tall and a box with a background, no size and a content 60 by 24
- **THEN** the box is drawn at 120, 0 and is 120 by 100, on the web and on Photon

#### Scenario: An item with a size of its own

- **WHEN** the second item states 60 by 24
- **THEN** it is drawn 60 by 24 at its cell's start, on the web and on Photon

#### Scenario: A gallery's card

- **WHEN** an item is a `Pressable` around a `Column` of a picture that fills its width at an aspect of 2, and a line under it
- **THEN** the picture is as wide as the column, 120, and 60 tall, on the web and on Photon

#### Scenario: An item over two columns

- **WHEN** a grid 240 wide of three flexible columns holds an item 100 tall and a box with no size whose `GridSpan` is 2
- **THEN** the box is 160 by 100, on the web and on Photon

#### Scenario: A bar in the tallest item

- **WHEN** the tallest item of a row is a `Row` 100 tall that holds a bar whose height is `Fill`
- **THEN** the bar is 100 tall, on the web and on Photon

#### Scenario: A grid that nothing stretches

- **WHEN** Photon lays out a grid of 200 items, each as tall as its row
- **THEN** each is measured once

### Requirement: A grid of a known size shares the room its tracks leave

A `Grid` that states a height, fills one that is known or is stretched to one SHALL share what its rows and their gaps leave of
it equally among its rows. A `Grid` whose width is known in the same way, or that a box holds, and none of whose columns is
flexible SHALL share what its columns and their gaps leave of it equally among its `GridTrack.Auto` columns. A fixed column
SHALL keep its width, and a flexible one SHALL take the whole of what is left. A grid whose size comes from its content, and one
whose tracks do not fit it, SHALL share nothing. All of it SHALL hold on the web and on Photon.

#### Scenario: A grid with a height

- **WHEN** a grid 160 tall with a gap of 10 holds two rows whose items are 24 tall
- **THEN** its rows are 75 tall each, and the second starts at 85, on the web and on Photon

#### Scenario: Automatic columns beside a fixed one

- **WHEN** a grid 240 wide of `[GridTrack.Auto, GridTrack.Fixed(80), GridTrack.Auto]` holds items 60 wide
- **THEN** its columns are 80, 80 and 80 wide, on the web and on Photon

#### Scenario: A flexible column beside an automatic one

- **WHEN** a grid 240 wide of `[GridTrack.Auto, GridTrack.Flex()]` holds items 60 wide
- **THEN** its columns are 60 and 180 wide, on the web and on Photon

#### Scenario: A grid in a scroller

- **WHEN** a scroller 160 tall holds a grid of two rows whose items are 24 tall, and one that scrolls sideways a grid of five automatic columns whose items are 60 wide
- **THEN** the rows are 24 tall and the columns 60 wide, on the web and on Photon
