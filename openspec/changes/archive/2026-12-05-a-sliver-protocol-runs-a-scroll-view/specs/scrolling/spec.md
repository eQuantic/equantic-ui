## ADDED Requirements

### Requirement: A scroll view is composed of slivers

`CustomScrollView` SHALL lay its slivers out in order along its axis, each from a `SliverConstraints` stating how far
the view has scrolled past the sliver's start, how much of the viewport remains from where it appears, how much of
the viewport and of the overscan beyond its far edge remains from there, the viewport's extent and the overscan kept
built beyond each edge, and SHALL place each after the scroll extents the
slivers before it answered in their `SliverGeometry`. Each sliver SHALL build only what its constraints show, and the
rest of its extent SHALL be a spacer, so the content's extent is the whole of every sliver's. The view SHALL build
again only when a sliver's built range moves. An app SHALL write a sliver of its own by deriving from `Sliver`, and it
SHALL run on every target as the catalog's do.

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

### Requirement: A list builds only what is visible, of a fixed extent or an extent builder

`SliverList` SHALL take its items' extent as a fixed `itemExtent` or as an `itemExtentBuilder` answering each item's
extent by index, SHALL answer its scroll extent as the sum of its items' extents, and SHALL build only the items its
constraints show, with the overscan, by arithmetic over the extents and without measuring a child.

#### Scenario: Items of their own extents

- **WHEN** a `SliverList` of 1000 items whose extent is 20 points for an even index and 60 for an odd one is scrolled
  to 4000 points in a viewport of 400 points, on the web and on Photon
- **THEN** it builds the items from 100 to 109, with the overscan around them, and its scroll extent is 40000 points

### Requirement: ListView is a scroll view of one list

`ListView(count, itemExtent, itemBuilder)` SHALL be a `CustomScrollView` of one `SliverList` of that fixed extent, and
SHALL behave as it did: it builds a screenful whatever its count, its scrollbar measures the whole list, and a scroll
that moves no window builds nothing.

#### Scenario: Ten thousand rows

- **WHEN** a `ListView` of 10000 rows of 44 points is drawn in a viewport of 600 points
- **THEN** it builds about one screenful of rows and its content's extent is 440000 points, on both targets
