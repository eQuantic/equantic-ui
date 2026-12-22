## MODIFIED Requirements

### Requirement: A scroll view is composed of slivers

`CustomScrollView` SHALL lay its slivers out in order along its axis, each from a `SliverConstraints` stating how far
the view has scrolled past the sliver's start, how much of the viewport remains from where it appears, how much of
the viewport and of the overscan beyond its far edge remains from there, the viewport's extent, the viewport's extent
ACROSS the axis (`CrossAxisExtent`, Flutter's `crossAxisExtent`) and the overscan kept built beyond each edge, and
SHALL place each after the scroll extents the slivers before it answered in their `SliverGeometry`. A
`SliverMainAxisGroup` SHALL hand each of its slivers the cross-axis extent it was handed. Before the scroll view's
viewport is reported, the cross-axis extent SHALL be the view's width when the view states a fixed one, and the
view's cross-axis guess of 800 points otherwise, as its main-axis extent is its viewport guess. Each sliver SHALL build only what its constraints show, and the rest of its extent SHALL be a spacer, so
the content's extent is the whole of every sliver's. The view SHALL build again only when a sliver's built range
moves or the viewport's size changes. When the content ends before the offset, as a grid's does when it is made wider at its
end, the slivers SHALL be laid out at the farthest offset there is, so no frame shows the view empty. An app SHALL write a sliver of its own by deriving from `Sliver`, and it SHALL
run on every target as the catalog's do.

#### Scenario: Two lists in one scroll view

- **WHEN** a `CustomScrollView` holds a list of 100 items of 40 points and then a list of 100 items of 20 points, in a
  viewport of 400 points scrolled to 4200 points, on the web and on Photon
- **THEN** the first list builds nothing in view and the second builds the items from 10 to 29, with the overscan
  around them, and the content's extent is 6000 points

#### Scenario: A list below the view builds only what the overscan reaches

- **WHEN** a `CustomScrollView` at the top holds a list of 10 items of 50 points, then two lists of 100 items of 20
  points, in a viewport of 400 points with an overscan of 250, on the web and on Photon
- **THEN** the second list, starting at 500 points, builds the items from 0 to 7, which the overscan reaches up to 650
  points, and the third, starting at 2500 points, builds nothing

#### Scenario: A scroll inside a window builds nothing

- **WHEN** a list in a `CustomScrollView` is scrolled by fewer points than one item, with the window it built still
  covering the viewport
- **THEN** nothing is built again

#### Scenario: Every sliver is handed the width of the view

- **WHEN** a sliver of the app's own stands in a `CustomScrollView` whose viewport is reported 630 points wide and 400
  tall, and a second one stands inside a `SliverMainAxisGroup` of the same view, on the web and on Photon
- **THEN** both are handed a `CrossAxisExtent` of 630 points

#### Scenario: A wider viewport builds again

- **WHEN** the viewport of a `CustomScrollView` scrolled to 0 widens from 630 to 850 points and keeps its height
- **THEN** the view builds again, and every sliver is handed a `CrossAxisExtent` of 850 points

#### Scenario: A grid made wider at its end

- **WHEN** a `SliverGrid` of 600 tiles of a maximum of 150 points, spacings of 10 and an aspect ratio of 4 to 3 stands in a
  view 590 points wide and 400 tall, scrolled to its end, and the view is made 680 points wide, on the web and on Photon
- **THEN** the build that knows the new width holds the tiles from 565 to 599, before the offset is brought back

## ADDED Requirements

### Requirement: A scroll view reports its viewport's size

A `ScrollView` SHALL report through `OnViewportChanged` the `Size` of its viewport, the room inside the scroller with
a scrollbar that takes space left out, once it is known and again whenever its width or its height changes, on the
web and on Photon. When the scrollbar comes and goes with what is laid out in the reported size, while the view's own
box stays as it is, the report SHALL settle on the size beside the scrollbar until the box changes.

#### Scenario: A wider viewport is reported

- **WHEN** a vertical `ScrollView` 300 points wide and 400 tall is drawn, then made 500 points wide and kept 400 tall,
  on the web and on Photon
- **THEN** it reports a `Size` of 300 by 400, then a `Size` of 500 by 400

#### Scenario: A scrollbar that comes and goes with the width

- **WHEN** a browser's scrollbar takes 15 pixels of a view 680 wide, and its content overflows laid out in 680 and fits laid
  out in 665
- **THEN** the view reports 680 and 665 at most twice each, and stays at 665 until it is made wider or narrower

### Requirement: A grid is a sliver that builds only the rows in view

`SliverGrid(count, gridDelegate, itemBuilder)` SHALL lay `count` tiles out in rows by the `SliverGridLayout` its
delegate answers for its constraints, left to right in the reading direction and top to bottom, SHALL answer a
scroll extent of `rows × MainAxisStride − mainAxisSpacing`, with `rows` the count of rows that holds every tile, and
SHALL build only whole rows: the rows the viewport and its overscan reach, from the first tile of the first such row
to the last tile of the last one, never past the last tile. It SHALL build no tile when it starts past the overscan,
ended before it, or has a main-axis stride of 0. A layout of no column, or of a stride shorter than its tile, SHALL be
refused with what the delegate answered. Each tile SHALL be exactly `ChildCrossAxisExtent` by
`ChildMainAxisExtent`, whatever `itemBuilder` returns. It SHALL work after and before other slivers and inside a
`SliverMainAxisGroup`, on the web and on Photon.

#### Scenario: A grid of four columns builds the rows in reach

- **WHEN** a `SliverGrid` of 1000 tiles of four columns and a main-axis extent of 100 points stands alone in a
  `CustomScrollView` 400 points wide and 400 tall, with an overscan of 250, scrolled to 2000 points, on the web and on
  Photon
- **THEN** it builds the tiles from 68 to 107, each 100 by 100 points, and its scroll extent is 25000 points

#### Scenario: A list followed by a grid

- **WHEN** a `CustomScrollView` 630 points wide and 400 tall, with an overscan of 250, holds a `SliverList` of 100
  items of 40 points and then a `SliverGrid` of 200 tiles of the maximum-extent delegate with a maximum of 200 points,
  spacings of 10 and an aspect ratio of 1, and is scrolled to 5600 points, on the web and on Photon
- **THEN** the list builds nothing, the grid has four columns of tiles 150 by 150 points and builds the tiles from 32
  to 59, and the content's extent is 11990 points

#### Scenario: A grid below the view builds only the row the overscan reaches

- **WHEN** the same grid follows a list of 10 items of 50 points in that view, at the top
- **THEN** the grid builds the tiles from 0 to 3, its first row, which the overscan reaches up to 650 points

#### Scenario: The last row is partial

- **WHEN** a `SliverGrid` of 202 tiles of four columns is scrolled to its end
- **THEN** its last row holds two tiles, it builds no tile past 201, and its scroll extent counts 51 rows

#### Scenario: Before the width is reported, the grid builds its first window against a guess

- **WHEN** a `SliverGrid` of the maximum-extent delegate stands in a `CustomScrollView` whose width is not fixed,
  before the viewport is reported
- **THEN** it is handed the view's cross-axis guess of 800 points and builds its first window against it, so a page
  rendered on the server holds its first tiles, and once a viewport of 630 by 400 points is reported at offset 0 it
  builds the tiles from 0 to 19

#### Scenario: A fixed count serves its columns whatever the width

- **WHEN** a `SliverGrid` of `SliverGridDelegateWithFixedCrossAxisCount(3)` is rendered before its view's width is
  reported
- **THEN** it builds three columns, as it does once the width is reported

### Requirement: A grid delegate states its columns as Flutter's do

`SliverGridDelegateWithFixedCrossAxisCount(crossAxisCount, mainAxisSpacing, crossAxisSpacing, childAspectRatio,
mainAxisExtent)` SHALL answer `crossAxisCount` columns. `SliverGridDelegateWithMaxCrossAxisExtent(maxCrossAxisExtent,
mainAxisSpacing, crossAxisSpacing, childAspectRatio, mainAxisExtent)` SHALL answer the fewest columns, at least one,
whose tiles are no wider than `maxCrossAxisExtent`: `max(1, ceil((crossAxisExtent + crossAxisSpacing) /
(maxCrossAxisExtent + crossAxisSpacing)))`, computed in single precision on every target. For both, a tile's
cross-axis extent SHALL be `max(0, crossAxisExtent − crossAxisSpacing × (columns − 1)) / columns`, its main-axis
extent SHALL be `mainAxisExtent` when one is given and its cross-axis extent over `childAspectRatio` otherwise, the
main-axis stride its main-axis extent plus `mainAxisSpacing`, and the cross-axis stride its cross-axis extent plus
`crossAxisSpacing`. The defaults SHALL be Flutter's: spacings of 0 and an aspect ratio of 1. A delegate SHALL refuse,
where it is constructed, a column count under 1, a maximum not above 0, a negative spacing, an aspect ratio not above
0 or not finite, and a negative or non-finite main-axis extent, naming the argument.

#### Scenario: The maximum is a maximum, spacing included

- **WHEN** the maximum-extent delegate with a maximum of 200 points and a cross-axis spacing of 10 lays out a width of
  630 points
- **THEN** it answers four columns of 150 points, where a count of `ceil(630 / 210)` would draw three of 203.33 points
  and a minimum of 200 would draw three

#### Scenario: A width the maximum divides exactly

- **WHEN** the same delegate lays out a width of 620 points
- **THEN** it answers three columns of 200 points

#### Scenario: A view narrower than one tile

- **WHEN** the same delegate lays out a width of 150 points
- **THEN** it answers one column of 150 points

#### Scenario: A main-axis extent wins over the aspect ratio

- **WHEN** a delegate of a fixed count of three, a cross-axis spacing of 12, an aspect ratio of 0.75 and no main-axis
  extent lays out a width of 600 points, and then the same delegate with a main-axis extent of 120
- **THEN** the first answers tiles 192 wide and 256 tall, and the second tiles 192 wide and 120 tall

#### Scenario: A delegate that cannot lay out is refused

- **WHEN** a delegate is constructed with a column count of 0, or an aspect ratio of 0
- **THEN** the constructor throws an `ArgumentOutOfRangeException` naming `crossAxisCount`, or `childAspectRatio`
