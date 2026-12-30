## MODIFIED Requirements

### Requirement: A pinned header is above the content it pins over

A pinned header SHALL be painted above its parent's other children, and SHALL take the presses on it over the
content scrolled under it, on Photon as on the web, where it is sticky on a plane above the content. A floating
header SHALL be a band above a pinned one. What its parent's other children draw SHALL include the headers pinned
inside them, at any depth, so a section's header that is pushed off SHALL go under the header it was pinned below. A
header that components build, or that wrappers that draw no box hold, SHALL be a pinned header to its siblings, as one
written there is. On the web a pinned header SHALL stay above what elevation lifts, however many it stands
under, and what opens from inside it (a dialog, a menu, a tooltip) SHALL be over every pinned header, with the header it
opened from kept in its place among them. Its focus stops, its shortcuts and its live regions SHALL keep
their place in the document: Tab SHALL reach the header where it stands among its siblings, of two bindings of one chord the later
in the document SHALL answer, and two live regions that change together SHALL be said in the document's order.

#### Scenario: Rows scrolled under a header

- **WHEN** a list scrolls 100 under a 40-tall pinned header, so that a row lies under it
- **THEN** the header is what is drawn at its point and a press there is the header's, and below it the row is pressed

#### Scenario: Tab and a chord

- **WHEN** the header holds a control, binds Escape and has a live status line, and a row after it binds Escape and
  has one too
- **THEN** Tab reaches the header before the rows, Escape is the row's, and when both lines change together the
  header's is said first

#### Scenario: A floating header over a pinned one

- **WHEN** a floating header and a pinned one lie at one place, the floating one first among its siblings
- **THEN** the floating one is drawn on top and takes the press

#### Scenario: A section's header is pushed off under the bar

- **WHEN** a scroll view holds an app bar whose toolbar is 56 tall and then sections that pin a 40-tall header, and a
  section's end pushes its header up to 32, in chromium, in firefox and on Photon
- **THEN** what is drawn at 44, across the whole view, is the bar

#### Scenario: A menu opened from a section's header

- **WHEN** a section's header stands under an app bar and a menu written inside that header is open over the bar, in
  chromium and in firefox
- **THEN** the menu is what is drawn at its points and takes the presses there, and beside it the bar is over the header

#### Scenario: A tooltip dismissed in a section's header

- **WHEN** a tooltip opens from a section's header that stands under the bar, and Escape hides it while its control keeps
  the focus or the pointer, in chromium and in firefox
- **THEN** the tooltip is over the bar while it shows, and the bar is what is drawn there once it is hidden

#### Scenario: A header a component builds

- **WHEN** the first child of a scrolled column is a component that builds a pinned header, or an `InView` around one, on
  the web and on Photon
- **THEN** the header is what is drawn at its point and a press there is the header's

### Requirement: A scroll view is composed of slivers

`CustomScrollView` SHALL lay its slivers out in order along its axis, each from a `SliverConstraints` stating how far
the view has scrolled past the sliver's start, how much of the viewport remains from where it appears, how much of
the viewport and of the overscan beyond its far edge remains from there, the viewport's extent, the viewport's extent
ACROSS the axis (`CrossAxisExtent`, Flutter's `crossAxisExtent`) and the overscan kept built beyond each edge, and
SHALL place each after the scroll extents the slivers before it answered in their `SliverGeometry`. A
`SliverMainAxisGroup` SHALL hand each of its slivers the cross-axis extent it was handed. Before the scroll view's
viewport is reported, the cross-axis extent SHALL be the view's width when the view states a fixed one, and the
view's cross-axis guess of 800 points otherwise, and its main-axis extent SHALL be the view's height when the view states
a fixed one, and its viewport guess otherwise. Each sliver SHALL build only what its constraints show, and the rest of its extent SHALL be a spacer, so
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

#### Scenario: Before the height is reported, a view of a fixed height builds against it

- **WHEN** a `CustomScrollView` of a fixed height of 1400 points, or of 300, builds before its viewport is reported, on
  the web and on Photon
- **THEN** its slivers are handed a viewport of that height, and those of a view that states no height are handed the
  guess of 800
