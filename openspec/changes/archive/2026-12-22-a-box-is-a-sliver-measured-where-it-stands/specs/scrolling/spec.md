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
moves, by a scroll or by a box measured, when the viewport's size changes, or when its offset has to be corrected. When
the content ends before the offset, as a grid's does when it is made wider at its end, the slivers SHALL be laid out at
the farthest offset there is, so no frame shows the view empty. An app SHALL write a sliver of its own by deriving from `Sliver`, and it SHALL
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

### Requirement: A node reports its child's size

`Measured(child, onChanged)` SHALL report the `Size` its child was laid out at, once it is first laid out and again each
time its width or its height changes, on the web and on Photon. It SHALL take no space of its own, draw nothing and be
nothing to a reader. It SHALL report nothing while its child is not laid out: in a page rendered on the server, or in a
part of the page that is not displayed. The size SHALL be the laid-out one, fractions included and transforms left out.

#### Scenario: A box that grows is reported again

- **WHEN** a `Measured` around a box 200 points wide and 100 tall is drawn, the box is then made 260 tall, and the tree
  is then built again with nothing changed, on the web and on Photon
- **THEN** it reports 200 by 100, then 200 by 260, and nothing for the last build

#### Scenario: A child narrower than the column it stands in

- **WHEN** a column 590 points wide that stretches what it holds has a `Measured` around a box 200 points wide and 100
  tall, and the column is then made 400 wide, on the web and on Photon
- **THEN** it reports 200 by 100, and nothing when the column changes

#### Scenario: A box that is not displayed is not reported as empty

- **WHEN** the part of the page a `Measured` stands in stops being displayed in the browser, and is displayed again at
  the same size
- **THEN** nothing is reported, and in particular no size of 0 by 0

### Requirement: A box is a sliver measured where it stands

`SliverToBoxAdapter(child)` SHALL lay its child out across the whole width of the view and as tall as its content, and
SHALL answer as its scroll extent the height that was last measured there. Its paint extent SHALL be `clamp(extent -
scrollOffset, 0, remainingPaintExtent)` and it SHALL answer no obstruction. It SHALL be built whenever its parent builds,
wherever the view has scrolled to. A box never measured SHALL count as an extent of 0, so the slivers after it build at
least what they show at the top of the view. The slivers after it SHALL be laid out from the measured extent, and again
whenever the box changes size.

#### Scenario: A box between two lists

- **WHEN** a `CustomScrollView` 400 points tall with an overscan of 250 holds a `SliverList` of 10 items of 50 points, a
  `SliverToBoxAdapter` of a box whose content is 300 points tall, and a `SliverList` of 100 items of 20 points, on the
  web and on Photon
- **THEN** at the top the second list, which starts at 800 points, builds nothing; scrolled to 1000 points it builds the
  items from 0 to 42; and the content's extent is 2800 points

#### Scenario: Before anything is measured

- **WHEN** the same view is rendered on the server, where its viewport is the guess of 800 points
- **THEN** the page holds the box's content and the second list's items from 0 to 27, as if the list started at 500

#### Scenario: The geometry of a measured box

- **WHEN** a box measured 300 points tall is laid out at a scroll offset of 100 with 400 points remaining to paint, and
  at a scroll offset of 0 with 120 remaining
- **THEN** it answers a scroll extent of 300 both times, paint extents of 200 and 120, an obstruction of 0 and a built
  range of its one child

#### Scenario: A box under a pinned header

- **WHEN** a view holds a pinned header of 40 points, a box, and a second pinned header of 20 points
- **THEN** the box and the second header are both handed an `Overlap` of 40, whatever the box measures

#### Scenario: A box out of view keeps what it holds

- **WHEN** text is typed into a field in a box at the top of a view, and the view is scrolled 5000 points and back
- **THEN** the field holds the text, on the web and on Photon

#### Scenario: A view at rest

- **WHEN** a view that holds a box has been measured and nothing changes
- **THEN** nothing is built again, and Photon asks for no frame

### Requirement: A measurement stays with its box

A box's measurement SHALL be kept by the view, at the box's place: the places of the groups around it, and in its own
parent its child's `Key` when it has one, or its index when it has none. It SHALL survive the app building the slivers
again and a group leaving the build, and SHALL go when no sliver stands at its place any more. `SliverContext.At(index, sliver)`
SHALL give a group of the app's own the context of each sliver it holds. Two boxes measured at one place in one build
SHALL be refused with an exception that names `SliverContext.At`.

#### Scenario: The app builds its slivers again

- **WHEN** the component that holds the view builds again with new sliver instances and nothing else changed
- **THEN** the slivers after the box are handed the measured extent in the first build that follows, not 0

#### Scenario: A keyed box whose neighbour leaves

- **WHEN** a view holds a box keyed "a" measured 300 points tall, a box keyed "b" measured 100, and a sliver of the
  app's own, and is built again without "a"
- **THEN** the first build that follows places the app's sliver after 100 points

#### Scenario: Another box of the same height stands where one stood

- **WHEN** a sliver of the app's own holds two boxes of 100 points, each at a place of its own, shows the first, and is
  built again showing the second
- **THEN** the slivers after it are placed after 100 points once the second is measured, not after 0

#### Scenario: A box in a group that leaves the build

- **WHEN** a view 400 points tall with an overscan of 250 holds 20 groups of a header of 40 points, a box 80 tall and a
  list of 10 items of 50 points, and is scrolled until the first group is not built
- **THEN** the first group still counts 620 points in the content's extent

#### Scenario: An app's group that forgets the places

- **WHEN** a sliver of the app's own lays out and builds two `SliverToBoxAdapter`s with the context it was handed itself
- **THEN** the build throws, and the message names `SliverContext.At`

### Requirement: A box that resizes above the offset does not move what is read

When a box that starts before the view's offset and ends at or before it, the pinned headers over the view's start
counted, changes size, the view SHALL move its offset by the difference. When the box is in view or below it, the view
SHALL leave its offset where it is.

#### Scenario: An image loads above the reader

- **WHEN** the view of two lists around a box of 300 points is at 1000 points and the box grows to 500, on the web and
  on Photon
- **THEN** the offset becomes 1200, the second list's item 10 is at the view's top before and after, and its window is
  still the items from 0 to 42

#### Scenario: A disclosure opens in view

- **WHEN** the same view is at 600 points, inside the box, and the box grows from 300 to 500
- **THEN** the offset stays 600, and the second list's window goes from the items 0 to 22 to the items 0 to 12

#### Scenario: A section met for the first time from below

- **WHEN** the view of 20 groups, measured only where it was drawn at the top, is sent straight to 5000 points, where
  the ninth group's box of 80 points is drawn for the first time above the offset
- **THEN** the offset becomes 5080 and the content's extent 11200 points

#### Scenario: A box shrinks above a view near its end

- **WHEN** the view of two lists around a box of 300 points, 400 tall and so ending at 2400, is at 2300 points and the
  box shrinks to 100, which ends the content at 2200
- **THEN** the offset becomes 2100, not 2000, the second list's item 75 is at the view's top before and after, and the
  first build with the new offset holds every item in view

### Requirement: A scroll view takes a correction of its offset

`ScrollView.OffsetCorrection` SHALL be the running total of what the content before the view's offset has grown by. The
view SHALL move its offset by each change of it, once, and SHALL move nothing for the first value it states, nor for the
one it turns to the other axis with. A view that states none, the default, SHALL take no correction. A
scroll in flight SHALL go on, its destination moved by the same amount. The offset it goes to SHALL be reported through
`OnScrolled` and clamped to what the content can scroll, and what the clamp refuses SHALL be let go: it moves nothing with
a later change, nor under a finger that is scrolling the view. When content that shrank, or the shorter content of an
element that replaced the view's own, has pulled the view back to its end since the view was last heard, the change SHALL be counted from where the view stood before that. A finger that scrolls
the view SHALL move it from where it stands, whether it pressed before the end came nearer, between that and the
correction, or after both.

#### Scenario: A correction once

- **WHEN** a `ScrollView` at 1000 points is built with an `OffsetCorrection` of 200 after one of 0, and then again with 200
- **THEN** it stands at 1200 after the first and stays there after the second, on the web and on Photon

#### Scenario: A view that stated no total

- **WHEN** a `ScrollView` at 1000 points is built with no `OffsetCorrection`, then with one of 200, then with one of 250
- **THEN** it stands at 1000 after the first two and at 1050 after the third, on the web and on Photon

#### Scenario: A correction during a glide

- **WHEN** a wheel on Photon sent a view gliding from 1000 toward 400 points and a correction of 80 arrives on the way
- **THEN** the glide goes on and comes to rest at 480

#### Scenario: What the end refused is let go

- **WHEN** a `ScrollView` stands at its end, 2800 points, a correction of 50 arrives that the end refuses, the reader
  scrolls to 2300 and the total grows by 10 more
- **THEN** it stands at 2310, on the web and on Photon

#### Scenario: A finger at the end after a correction it refused

- **WHEN** a finger rests on a view on Photon that stands at its end, 2800 points, a correction of 50 arrives that the end
  refuses, and the finger drags the content down by 30
- **THEN** it stands at 2770

#### Scenario: A finger that presses between the end coming nearer and the correction

- **WHEN** a view on Photon stands at its end, 2800 points, its content shrinks by 200 so it is pulled back to 2600, a finger
  presses it, a correction of -200 arrives with the next build, and the finger drags the content down by 30
- **THEN** it stands at 2570

#### Scenario: A correction in another element

- **WHEN** a `ScrollView` stands at 2750 of 2800 points, the window crosses a threshold that draws it in the other arm of an
  `AdaptiveNode`, whose content ends at 2600, and a correction of -200 arrives with the next build
- **THEN** it stands at 2550, on the web and on Photon

#### Scenario: A view that turns

- **WHEN** a vertical `ScrollView` with an `Offset` of 1000 took a correction of 200, is built again as a horizontal one with
  a total of 500, and then with one of 560
- **THEN** it stands at 1000 across, and then at 1060, on the web and on Photon

#### Scenario: A correction after the end came nearer

- **WHEN** a `ScrollView` stands at 2750 of 2800 points, its content shrinks by 200 so it is pulled back to 2600, and a
  correction of -200 arrives with the next build
- **THEN** it stands at 2550, on the web and on Photon
