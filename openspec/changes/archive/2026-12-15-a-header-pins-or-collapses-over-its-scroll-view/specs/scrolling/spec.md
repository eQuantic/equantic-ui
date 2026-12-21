## ADDED Requirements

### Requirement: A header pins, or collapses and then pins, over its scroll view

A `Pinned` SHALL be drawn, on the web and on Photon, at `max(flow, min(Offset - CollapseExtent, end - extent))` from
the start of the viewport it pins to, where `flow` is where it stands in flow, `extent` its own extent along the axis,
and `end` the end of its parent's content box (the parent's extent less its padding and border on that side). It
SHALL be drawn there at every scroll offset, zero included. A `Pinned` nested in another SHALL pin inside it by the
same rule, its parent being the node that holds it. A `CollapseExtent` below zero SHALL be refused where it is
written.

#### Scenario: An app bar that collapses into its toolbar

- **WHEN** a `Pinned` with `CollapseExtent = 144` around a box 200 tall is the first child of a scroll view's content
  2000 tall, in a viewport 600 tall, scrolled to 0, 72, 144 and 1000 points, on the web and on Photon
- **THEN** its top is drawn at 0, -72, -144 and -144, so that 200, 128, 56 and 56 points of it show

#### Scenario: A section header is pushed off at its section's end

- **WHEN** a `Pinned` with `Offset = 56` around a box 40 tall is the first child of a column that runs from 200 to 800
  in the content, scrolled to 400, 730 and 800 points, on the web and on Photon
- **THEN** its top is drawn at 56, 30 and -40: pinned under the 56 points above it, then pushed up by its column's
  end, then gone

#### Scenario: A header in a padded section

- **WHEN** the column of the scenario above has a bottom padding of 20 and is scrolled to 710 points
- **THEN** its header's top is drawn at 30, ended by the column's content box and not by its outer edge

#### Scenario: A header that has room to go nowhere

- **WHEN** a `Pinned` with `CollapseExtent = 144` around a box 200 tall is the only child of a box 200 tall, scrolled to
  72 and 300 points
- **THEN** its top is drawn at -72 and -300, as the content's, on both targets

#### Scenario: A header whose offset is below its place

- **WHEN** a `Pinned` with `Offset = 56` is the first child of a scroll view's content, at scroll offset 0
- **THEN** its top is drawn at 56 on both targets, before any scroll

#### Scenario: A header taller than the box that holds it

- **WHEN** a `Pinned` around a box 40 tall stands 100 points into the content, in a box 30 tall, scrolled to 0 and 50
  points
- **THEN** its top is drawn at 100 and 50, where it stands in flow on both targets: its box ends before it does, so it
  is never pinned and never drawn above its place

### Requirement: A header sliver occupies its extent and collapses to its minimum

`SliverPersistentHeader(child, maxExtent, minExtent, pinned)` SHALL occupy `maxExtent` along the scroll axis, its
`minExtent` being `maxExtent` when it is not given. Pinned, it SHALL answer a paint extent of
`min(max(maxExtent - scrollOffset, minExtent), remainingPaintExtent)`, a `MaxScrollObstructionExtent` of `minExtent`,
and SHALL be built whenever its parent builds; it SHALL collapse to `minExtent` and stay drawn at the
`SliverConstraints.Overlap` it was given. Not pinned, it SHALL answer `clamp(maxExtent - scrollOffset, 0,
remainingPaintExtent)`, no obstruction, and be built only while its extent meets the cache; it SHALL collapse to
`minExtent` and then scroll away with the content. A `minExtent` above `maxExtent`, or either extent below zero, SHALL
be refused where it is written.

#### Scenario: A pinned header's geometry

- **WHEN** a pinned `SliverPersistentHeader` of `maxExtent` 200 and `minExtent` 56 is laid out at scroll offsets 0, 100
  and 2000 in a viewport of 600
- **THEN** it answers a scroll extent of 200 each time, paint extents of 200, 100 and 56, an obstruction of 56, and a
  built range of its one child each time

#### Scenario: A header that is not pinned leaves the build

- **WHEN** the same header, not pinned, is laid out at scroll offset 2000 with an overscan of 250
- **THEN** it answers a paint extent of 0 and builds nothing, and the view writes a spacer of 200 in its place

#### Scenario: A collapse builds nothing

- **WHEN** a `CustomScrollView` of that pinned header and a `SliverList` of 100 items of 50 points, in a viewport of 600
  with an overscan of 250, is scrolled from 10 to 40 points, on the web and on Photon
- **THEN** the view builds nothing again: the header was built and the list's window holds the items from 0 to 13 at
  both offsets

### Requirement: The headers before a sliver are its overlap

`CustomScrollView` and `SliverMainAxisGroup` SHALL hand each sliver a `SliverConstraints.Overlap` equal to the sum of
the `MaxScrollObstructionExtent` the slivers before it in the same parent answered, so a pinned header pins under the
pinned headers before it.

#### Scenario: A section header under the app bar

- **WHEN** a `CustomScrollView` holds a pinned header of extents 200 and 56, then a group that holds a pinned header of
  40
- **THEN** the group and its header are handed an overlap of 56, and the header pins 56 points from the viewport's
  start, under the app bar's toolbar, on both targets

### Requirement: A group lays its slivers out as one section

`SliverMainAxisGroup(slivers)` SHALL lay its slivers out in order from its own start, answer the sum of their scroll
extents and their geometries as its `Inner`, report no obstruction past its end, and build nothing while it lies wholly
before or past the cache. The view SHALL build again when any geometry in a sliver's `Inner` moves its built range, as
when the sliver's own does.

#### Scenario: A list windows inside a section

- **WHEN** a group holds a pinned header of 40 and a `SliverList` of 100 items of 20 points, and the view scrolls so the
  list's window moves while the group's own range does not
- **THEN** the view builds again, and the list builds its new window, on both targets

#### Scenario: A far section is not built

- **WHEN** a `CustomScrollView` holds 50 groups of a pinned header of 40 and a list of 10 items of 50 points, in a
  viewport of 600 at the top, with an overscan of 250
- **THEN** only the groups the viewport and the overscan reach build anything, the headers of the others included,
  and the content's extent is 27000 points

### Requirement: An app bar collapses into its toolbar

`SliverAppBar` SHALL occupy `expandedHeight`, or its toolbar's height when that is greater, and SHALL collapse to its
toolbar's height. Its toolbar (leading, actions) SHALL be drawn at the viewport's start while the bar collapses, by
layout on both targets, and SHALL scroll away with the bar's end when the bar is not pinned. Its title SHALL be ONE
node: the toolbar's when there is no `FlexibleSpaceBar`, otherwise the flexible title, drawn at the bar's bottom start
and scaled from `expandedTitleScale` to 1 as the bar collapses, its bottom start corner held in place. A
`FlexibleSpaceBar`'s background SHALL fade to nothing as the bar collapses and, once the bar has collapsed by `c`
points, SHALL have its top drawn at the bar's own top, `-c`, under `Pin` (it scrolls with the bar), at `-c / 4` under
`Parallax` (Flutter's quarter), and at the viewport's start under `None`, as Flutter's `_getCollapsePadding` places it.

#### Scenario: The field guide's bar

- **WHEN** a pinned `SliverAppBar` of `expandedHeight` 200, a toolbar of 56 with a back button and a search action, a
  title and a `FlexibleSpaceBar` over a cover is scrolled to 0, 72 and 144 points, on the web and on Photon
- **THEN** the toolbar is drawn at the viewport's start at each offset, the title's scale is 1.5, 1.25 and 1, the
  cover's opacity is 1, 0.5 and 0, and at 144 the bar shows 56 points with the title in the toolbar's band

#### Scenario: The theme's toolbar

- **WHEN** a `SliverAppBar` with no `style` of its own is laid out under a theme whose navigation slot sets an
  `AppBarHeight` of 64
- **THEN** it collapses to 64 points, as an `AppBar` under the same theme is 64 tall, the view having handed it its
  theme beside its constraints

#### Scenario: A bar that is not pinned

- **WHEN** the same bar, not pinned, is scrolled to 300 points
- **THEN** the bar and its toolbar have scrolled out of the viewport on both targets

### Requirement: The app bar's title is one heading

A `SliverAppBar`'s title SHALL be the screen's one level-1 heading at every stage of the collapse, on both targets,
and the reading order SHALL be the bar, then each section's header before its rows.

#### Scenario: Collapsed and expanded

- **WHEN** the field guide's bar is read at rest and collapsed, on the web and on Photon
- **THEN** each reading finds one level-1 heading, the title, and the first section's header before its first row
