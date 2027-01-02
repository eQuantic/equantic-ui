# scrolling Specification

## Purpose
How the wheel and the trackpad reach a scroller on Photon: on the axis they move, with the platform's
conventions for a wheel that only moves one way.

## Requirements

### Requirement: A wheel and a trackpad move a scroller on the axis they move

On Photon a trackpad's horizontal movement and a mouse's horizontal wheel SHALL reach the scroller
under the pointer on the horizontal axis, on macOS and on Windows. Shift with a vertical wheel SHALL
scroll horizontally on Windows, as the platform leaves that to the app; macOS already turns it into a
horizontal movement. A vertical wheel SHALL go to what scrolls vertically under the pointer, a scroll
view or a table, from the topmost out, and SHALL NOT move a scroller that only scrolls horizontally and
stands inside one of those or around it, at its end included. It SHALL move a horizontal scroller
sideways where nothing around it or inside it, under the pointer, has anywhere to go vertically. What
scrolls in the page behind a dialog SHALL NOT keep a strip of the dialog from moving sideways.

#### Scenario: A horizontal swipe on a Mac trackpad

- **WHEN** a trackpad swipes left over a horizontal scroll view on macOS
- **THEN** the scroll view moves right by the swipe's distance

#### Scenario: The tilt wheel on Windows

- **WHEN** a mouse wheel tilts right over a horizontal scroll view on Windows
- **THEN** the scroll view moves right

#### Scenario: Shift and the wheel on Windows

- **WHEN** the wheel moves down with Shift held over a horizontal scroll view on Windows
- **THEN** the scroll view moves right

#### Scenario: Code wider than its view

- **WHEN** a wheel moves 100 down eight times over a `CodeEditor` of 200 lines of 200 columns, in a window of 700 by 400
- **THEN** the code is at 800 down and 0 across, and a wheel past its last line moves nothing across

#### Scenario: A strip in a page

- **WHEN** a wheel moves 60 down over a horizontal scroll view in a page that scrolls
- **THEN** the page moves by 60 and the strip stays, and in a page that fits its window the strip moves by 60

#### Scenario: A column in a board

- **WHEN** a wheel goes on moving down over a column at its end, inside a board that scrolls horizontally
- **THEN** the board stays, and it moves when the wheel is over the board beside the column

### Requirement: A scroll view goes where the app asks, once per request

A `ScrollView` whose `Request` carries a version it has not honoured SHALL scroll to the request's offset,
clamped to what its content can scroll, on the web and on Photon, and SHALL report the offset it went to
through `OnScrolled`. A request it has honoured SHALL move nothing, however often the tree is built again,
so a reader's own scrolling after it stays. A glide whose range shrinks under it SHALL land at the new end.

#### Scenario: A request after the first frame

- **WHEN** a scroll view over content 2000 high in a viewport 300 high is drawn at offset 0, and built again
  with a request of version 1 for offset 900
- **THEN** it shows the content from 900, and `OnScrolled` reported 900

#### Scenario: A request already honoured

- **WHEN** that view is scrolled by the reader to 400 and built again with the same request
- **THEN** it stays at 400

#### Scenario: Past the end

- **WHEN** it is built with a request of version 2 for offset 5000
- **THEN** it shows the content from 1700, the end, and stays there when its content grows

### Requirement: A scroll view's content can fill its viewport

A `ScrollView` whose `FillViewport` is set SHALL lay its content out never smaller than its viewport, on the
web and on Photon, in the layout that sizes the viewport and with no size reported back: the content SHALL
take the viewport's extent on each axis on which it is smaller, and SHALL scroll only where it is longer. A size
the content states on an axis, a fixed one or the window's, SHALL stand. The viewport SHALL be the
room inside the scroller, with no scrollbar that takes space in it, so content that fills it never makes an
enclosing scroller scroll. A scroll view whose parent stretches it on an axis it hugs SHALL take the stretched
size on both targets.

#### Scenario: A short content

- **WHEN** a vertical scroll view 100 tall that fills its viewport holds a column 60 tall
- **THEN** the column is 100 tall and the scroll view has nothing to scroll

#### Scenario: A long content

- **WHEN** the same scroll view holds a column 240 tall
- **THEN** the column is 240 tall and the scroll view scrolls by 140

#### Scenario: Sideways, inside a stretched row

- **WHEN** a row 90 tall that stretches its children holds a horizontal scroll view that fills its viewport,
  around a box of 50 by 20
- **THEN** the scroll view is 90 tall and its content 90 tall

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

### Requirement: A scroll view with nothing to focus is a Tab stop that scrolls by keys

A scroll view whose content holds nothing that takes the keyboard SHALL be a Tab stop itself, on the web and on Photon,
so a person without a pointer can scroll it. Focused, it SHALL scroll a line with the arrows along its axis, a page
(seven eighths of its viewport) with Page Up, Page Down and the space bar, Shift going back, and to its ends with Home
and End. Tab SHALL still move the focus on. A scroll view whose content holds a control SHALL take no stop of its own.
The stop SHALL be decided from the tree, before layout, on both targets alike: the web writes the page before anything
is measured, so whether the content overflows cannot be known there, and Photon, which could know it, SHALL decide the
same, so a person meets the same stops on both. A scroll view whose content fits, or is still empty, is a stop too.

#### Scenario: A page of words

- **WHEN** a scroll view holding only words is drawn
- **THEN** it is the one Tab stop, carrying `tabindex="0"` on the web and a focus stop on Photon

#### Scenario: The keys of a focused scroller

- **WHEN** a focused scroll view of 500dp of content in 200dp takes ArrowDown, then PageDown, then End, then Home
- **THEN** its content stands at 40, then 215, then 300, then 0dp scrolled

#### Scenario: A scroll view holding a control

- **WHEN** a scroll view holding a button is drawn
- **THEN** the button is the one Tab stop

#### Scenario: A scroll view whose content fits

- **WHEN** a scroll view of 200dp holding one short word, or an empty column, is drawn
- **THEN** it is one Tab stop on the web and on Photon, as a view that overflows is

### Requirement: A header pins, or collapses and then pins, over its scroll view

A `Pinned` that does not float SHALL be drawn, on the web and on Photon, at
`max(flow, min(Offset - CollapseExtent, end - extent))` from the start of the viewport it pins to, where `flow` is where
it stands in flow, `extent` its own extent along the axis, and `end` the end of its parent's content box (the parent's
extent less its padding and border on that side). It SHALL be drawn there at every scroll offset, zero included. A
`Pinned` nested in another SHALL pin inside it by the same rule, its parent being the node that holds it. A
`CollapseExtent` below zero SHALL be refused where it is written.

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
`Parallax` (Flutter's quarter), and at the viewport's start under `None`, as Flutter's `_getCollapsePadding` places it. It
SHALL be cut at the bar's edges, as Flutter's `ClipRect` cuts it: past the bar's end it SHALL paint nothing and take no
press, at every offset and under every mode, on the web and on Photon.

#### Scenario: The field guide's bar

- **WHEN** a pinned `SliverAppBar` of `expandedHeight` 200, a toolbar of 56 with a back button and a search action, a
  title and a `FlexibleSpaceBar` over a cover is scrolled to 0, 72 and 144 points, on the web and on Photon
- **THEN** the toolbar is drawn at the viewport's start at each offset, the title's scale is 1.5, 1.25 and 1, the
  cover's opacity is 1, 0.5 and 0, and at 144 the bar shows 56 points with the title in the toolbar's band

#### Scenario: A row under a collapsed bar

- **WHEN** a pinned `SliverAppBar` of `expandedHeight` 200 over a `FlexibleSpaceBar` with a background is scrolled by 72
  points and then until it has collapsed, under each `CollapseMode`, in chromium, in firefox and on Photon
- **THEN** what is pressed anywhere under the bar's end, at 128 and at 56, is the row there and never the bar, and the
  background paints nothing there

#### Scenario: The theme's toolbar

- **WHEN** a `SliverAppBar` with no `style` of its own is laid out under a theme whose navigation slot sets an
  `AppBarHeight` of 64
- **THEN** it collapses to 64 points, as an `AppBar` under the same theme is 64 tall, the view having handed it its
  theme beside its constraints

#### Scenario: A bar that is not pinned

- **WHEN** the same bar, not pinned, is scrolled to 300 points
- **THEN** the bar and its toolbar have scrolled out of the viewport on both targets

### Requirement: The app bar's title is one heading

A `SliverAppBar`'s title SHALL be one heading at every stage of the collapse, on both targets, of the level its
`headingLevel` says: 1 by default, the screen's own, and 2 to 6 for a bar over a part of the screen, any other number
refused by the constructor. The reading order SHALL be the bar, then each section's header before its rows.

#### Scenario: Collapsed and expanded

- **WHEN** the field guide's bar is read at rest and collapsed, on the web and on Photon
- **THEN** each reading finds one level-1 heading, the title, and the first section's header before its first row

#### Scenario: A bar over a part of the screen

- **WHEN** a pinned `SliverAppBar("Field guide", …, headingLevel: 2)` is read at rest and collapsed
- **THEN** each reading finds one heading of the bar, "Field guide", at level 2

### Requirement: A floating header is fixed to the window

A floating `Pinned` SHALL stand at its offset from the window's top, across the window's width, on the web and on
Photon, whatever scroll view it is written in and however far that view has scrolled. It SHALL take no room and no
gap in its parent, written there or built by a component there. It SHALL be drawn above the whole page and take the
presses there, and the scrollers and clipping boxes it is written in SHALL clip none of what it draws or of the presses
it takes. Its focus stops, shortcuts and live regions SHALL keep its place in the document.

#### Scenario: At rest

- **WHEN** a column with a gap of 10 in a scroll view narrower than the window holds a floating header 40 tall at 8
  from the top, then rows 60 tall
- **THEN** the header stands at 8 across the window's width, the first row at 0 and the second at 70

#### Scenario: Scrolled

- **WHEN** the view scrolls 100
- **THEN** the header stays where it was and the rows move under it, and the header is drawn and pressed there,
  past the scroll view's edge too

#### Scenario: Built by a component, beside an aside

- **WHEN** a component builds the floating header, or a panel is drawn after the scroll view it is written in
- **THEN** the header is drawn above the rows and the panel and takes the press there, and Tab still reaches it
  where it is written

### Requirement: A pinned node is as tall as its content

A `Pinned` in flow SHALL be as tall as its child, whatever holds it, on every target: a `Flexible`'s slot, a row that
stretches its children, a column. It travels inside what holds it, so one stretched to that height would have nowhere to
go. It SHALL fill the width it is given, as any other child does.

#### Scenario: A rail in a share of a stretched row

- **WHEN** a row 160 tall that stretches its children holds `Flexible(Pinned(a rail 24 tall by its content))`
- **THEN** the rail is 24 tall and as wide as the share, and stays pinned while the row scrolls past, on the web and on
  Photon

#### Scenario: A rail that is the row's own child

- **WHEN** the row holds the `Pinned` itself, with no share
- **THEN** the rail is 24 tall

### Requirement: The first movement of a scroll view starts where the view stands

On Photon a wheel's notch, or a line or a page by the keyboard, SHALL glide from where the view stands on screen, the
`Offset` it was first drawn with when nothing has moved it yet, and every offset it reports on the way SHALL lie between there and
its target. A movement that moves nothing SHALL leave the view where it stands and ask for no frame.

#### Scenario: A view opened at an offset

- **WHEN** a scroll view 200 high over content 3000 high is built with an offset of 1000 and the wheel moves it down
  by 100
- **THEN** every offset it reports is between 1000 and 1100, and it lands at 1100

#### Scenario: A notch that moves nothing

- **WHEN** the wheel moves up over a view that stands at 0
- **THEN** nothing glides, and the view stands at 0

### Requirement: A scroll view says where it stands as it comes on screen

A `ScrollView` SHALL say through `OnScrolled` where it stands once it is on screen, before anyone scrolls it, on the web and on
Photon: a view a browser puts in a new element, or one its reader scrolled before the page's code came, stands where its
component did not put it, and a component that builds only what is in view builds it there.

#### Scenario: A component moved within its page

- **WHEN** an app moves an editor it keeps, scrolled to line 5,000, to the other side of a preview
- **THEN** its new view stands at the top, `OnScrolled` reports 0, and the lines there are drawn with nobody scrolling

#### Scenario: A reader who scrolled the server's page

- **WHEN** a reader scrolls a view of the page a server wrote to 3,000 before its code arrives
- **THEN** `OnScrolled` reports 3,000

#### Scenario: A view the window does not show

- **WHEN** a view is mounted in an arm the window does not show, and the window then shows it
- **THEN** `OnScrolled` reports nothing until then, and where it stands once it does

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

### Requirement: A glide starts from its own first frame

On Photon the first frame of a glide from rest SHALL be its beginning: it draws the scroll view where it stands, and each
frame after it moves the view by the time since the frame before. How long the window rested before the wheel, the key or
the fling that started the glide SHALL change nothing in how it moves, and a glide asked for while another still moves the
view SHALL go on from the frame before.

#### Scenario: A wheel's notch after a pause

- **WHEN** a window has drawn nothing for an hour, and a wheel's notch of 200 dp reaches a scroll view whose frames are then drawn 16 ms apart
- **THEN** the first six frames draw the offsets that they draw when the notch comes with no pause, and no two of them are the same

#### Scenario: A glide after one that landed

- **WHEN** a glide has landed, five seconds pass with no frame, and a second notch reaches the scroll view
- **THEN** the first frame draws the view where the first glide left it, and the second one moves it by one frame's part of the glide

### Requirement: A finger moves the scroll view that goes its way

On Photon a press SHALL offer the finger to the nearest scroll view under it and to the nearest one around that on the other
axis. Once the finger has gone past the slop it SHALL take the one it has gone further along, and keep it until it lifts,
whichever way it goes from there. A surface that is dragged SHALL keep its own axis, and leave the other to a scroll view around
it or inside it, by the same rule, for a finger and a pen. A surface dragged in a table's cell is the exception: the table
lets go of that press, and nothing around the table SHALL take it. A mouse that pressed a surface that is dragged SHALL drag it
alone. The page behind a dialog SHALL take no part in a press on a strip of the dialog that scrolls, or on a dragged surface of it.

#### Scenario: A strip in a page

- **WHEN** a finger goes 100 up over a horizontal scroll view inside a vertical one
- **THEN** the vertical one moves by 100 and the horizontal one stays, and the control the press began on is not pressed

#### Scenario: Sideways on the same strip

- **WHEN** the finger goes 100 to the left from the same place
- **THEN** the horizontal one moves by 100 and the vertical one stays

#### Scenario: A drag that turns

- **WHEN** the finger goes 60 up, and then 90 to the left without lifting
- **THEN** the vertical one stays at 60 and the horizontal one has not moved

#### Scenario: A row that swipes in a list

- **WHEN** a finger goes 100 up over a horizontal `Draggable` that is a row of a vertical scroll view
- **THEN** the list moves by 100, and the row reports nothing

#### Scenario: A mouse on a surface that is dragged

- **WHEN** a mouse presses that row, goes 40 up and 3 to the left, and then 57 more to the left
- **THEN** the row opens by 60, and the list stays

#### Scenario: A strip in a dialog

- **WHEN** a finger goes 100 up over a horizontal scroll view in a dialog, over a page that scrolls
- **THEN** neither moves

### Requirement: The keyboard brings a control out of every scroll view that hides it

On Photon, when the focus reaches a control by Tab or Shift+Tab, every scroll view around it that hides it SHALL move, each on
its own axis, until the control is in the window.

#### Scenario: A control in a strip in a page

- **WHEN** Tab reaches a button 820 to the right in a horizontal scroll view and 432 down the vertical one around it, in a
  window of 300 by 200
- **THEN** the button is in the window, across and down, and Shift+Tab back to the first brings that one in

#### Scenario: Two vertical views

- **WHEN** Tab reaches a button that a vertical scroll view hides, inside another whose window ends above it
- **THEN** both have moved, and the button is in the window

### Requirement: A scroll view's offset is where it starts

A `ScrollView` SHALL read its `Offset` when it is first drawn, clamped to what its content can scroll then, and never
again, on the web and on Photon. Built again with another `Offset`, it SHALL stay where it stands, whether or not anyone
has scrolled it, and only the reader, a component that scrolls it or a `Request` SHALL move it. When its content grows
after it was first drawn, it SHALL stay where it stands. A view that turns to the other axis is drawn for the first time
on it, showing nothing of where it stood on the one it left, and a request it honoured there is honoured. An `Offset`, or
a request's, that is negative or no finite number is 0. Where a view stands is its position's: an element the browser
reuses for another view SHALL show that one at its own start, a view of the page a navigation brings included, and one
that replaces the view's own SHALL show it where it stood. A layout's position outlives its pages, and its scroll views
SHALL stay where they stand across a navigation. On Photon a frame that measures a view more than once SHALL read what
the measure it keeps says, and no other.

#### Scenario: A view built again with another offset

- **WHEN** a scroll view 200 high over content 800 high is drawn at an offset of 0, and built again with an offset of 500
  with nobody scrolling in between
- **THEN** it stands at 0, on the web and on Photon

#### Scenario: A view the reader scrolled, built again with an offset

- **WHEN** a scroll view is drawn at an offset of 0, the reader scrolls it to 300, and it is built again with an offset of
  500
- **THEN** it stands at 300, on the web and on Photon

#### Scenario: A view that turns

- **WHEN** a vertical scroll view drawn at an offset of 300 is built again as a horizontal one with an offset of 40
- **THEN** it stands at 40 across and 0 down, on the web and on Photon

#### Scenario: A view that turns with a request it honoured

- **WHEN** a vertical scroll view honoured a request of version 1 for offset 200, and is built again as a horizontal one
  with an offset of 40 and the same request
- **THEN** it stands at 40 across, on the web and on Photon

#### Scenario: An element another view scrolled

- **WHEN** the reader scrolls a view to 300, and another view, which asks for nothing, is drawn in the same element
- **THEN** it stands at 0, on the web as on Photon

#### Scenario: A sidebar each page builds, and one the layout builds

- **WHEN** two pages each build a sidebar in a scroll view, the reader scrolls it to 300 on the first, and follows a link
  to the second
- **THEN** the second page's sidebar stands at 0, and one the app's layout builds around both stands at 300

#### Scenario: Another element for the same view

- **WHEN** a view opened at 80 is scrolled by the reader to 300, and the window crosses a threshold that draws it in the
  other arm of an `AdaptiveNode`
- **THEN** it stands at 300, on the web and on Photon

#### Scenario: A view measured in two rooms

- **WHEN** a `LayoutBuilder` in a box at least 500 wide, in a row 300 wide, builds a view across a room of 600 or more
  and down a narrower one, and the reader turns the wheel by 50 three times on Photon
- **THEN** it stands at 150 down

#### Scenario: A view opened past what it holds

- **WHEN** a scroll view 200 high is drawn with an offset of 300 over content 300 high, and the content then grows to 800
- **THEN** it stands at 100 in both frames, on the web and on Photon

### Requirement: What a horizontal scroll view holds is as wide as it takes

A `ScrollView` on the horizontal axis SHALL lay its content out in a room with no end across, on the web as on Photon: the
content SHALL be as wide as it takes on one line, whatever part of the view it says it fills, and the view SHALL scroll to its
end, from the start as the reading direction has it. A width the content states, a fixed one or the window's, and the most it
says it may be SHALL stand, and a box that fills a view that fills its viewport and states its least width SHALL be the wider
of the two, as its own requirement says: on the web whatever draws it, a component, an adaptive child, a run or a wrapper that
takes its size, and in what fills the view, and on Photon where the view holds it itself. Where the outermost of what the view
holds takes its width from what is in it, a row, a column or a card that states none, such a box SHALL be as wide as it takes
on one line, and what stands after it SHALL be after all it holds. It SHALL be so in what fills the view too, inside a card of
a row, or of a column that starts, centres or ends its children, and in a grid with an `Auto` column that states no width.
Content narrower than the view fills it on both targets where the view fills its viewport. On the web it does without that
too, and there a control as wide as its own content SHALL keep that width. Content of a view that does not fill its viewport
SHALL keep its own height. A line, a column or a `Flexible` that holds the view itself SHALL be no wider for what the view
holds.

What fills has no width of its own to give the content: in a view that fills its viewport a `Canvas`, a `Drawing`, an `Image`
or a `WebFrame` that fills SHALL be as wide as the view, or as what stands with it where that is wider, and the view SHALL not
scroll for it. On the web it SHALL be so in a view that does not fill its viewport too, alone in the view and in whatever
takes its own width from what holds it: a box, a control the picture fills, a child that a column stretches, a layer of a
stack placed by its two edges, a cell of a grid whose columns all share or state their width, and a column itself, whichever
way it places its children. A control around a card or an adaptive child that holds the picture takes its width so where a view
that fills its viewport, a column that stretches, a `Flexible` or such a cell gives it one. What draws no box of its own between the two, an
adaptive child, a control of several nodes, a place watched for or what an animation builds, SHALL change none of this, however
many of them there are. In a row the picture takes, on its own as in a `Flexible`, what stands beside it leaves of the view, which is
nothing where that fills it. Anywhere else such a picture SHALL keep on the web the width the browser gives one, an image the
width of its file, so it is seen, and the view SHALL scroll to its end: in a card of a row, whether the row stretches it or
not, in a card a column starts, centres or ends, in a card in a control that nothing gives a width, in a layer that hugs, in a
scroll view in a row, and in every cell of a grid with an `Auto` column. Photon draws no `WebFrame`, so a frame's width is the web's alone to answer. A sideways view with no
width but that of what it holds SHALL take none from such a picture, on both targets, where it stands in no other, and on the
web where the other one holds a box that states its least width, which stands without a room.

`Flexible` children of a row
SHALL make the content as wide as what they hold takes together, and on the web each takes its share of that width.

#### Scenario: A line longer than the view

- **WHEN** a horizontal scroll view 342 wide holds a text of one line that takes 600, alone, in a box, in a column that
  starts its children, or beside another in a row, in a page that reads from left to right and in one that reads from right to
  left
- **THEN** the text is on one line with no ellipsis, and the view scrolls until its end is inside

#### Scenario: Cards of a fixed width

- **WHEN** the same view holds a row of three cards 160 wide, 8 apart, each with a word wider than it
- **THEN** the view scrolls by 154, and each word breaks inside its card

#### Scenario: A control narrower than the view

- **WHEN** the same view holds a `Button` that says "Save", on the web
- **THEN** the button is as wide as its own content, and as wide as the view where the view fills its viewport

#### Scenario: Content narrower than the view

- **WHEN** the same view, filling its viewport, holds a box around a short text
- **THEN** the box is 342 wide and the view has nothing to scroll

#### Scenario: A picture that fills a narrow view

- **WHEN** a horizontal scroll view 200 wide that fills its viewport holds a `Canvas`, a `Drawing`, an `Image` or a
  `WebFrame` that fills, alone or in a box or a column that fills
- **THEN** it is 200 wide, and the view has nothing to scroll

#### Scenario: A picture in a card, in a sideways view

- **WHEN** the same view holds a row of two boxes with padding, each with a picture that fills it, on the web
- **THEN** each picture is as wide as the browser makes one, and the view scrolls to the end of the second

#### Scenario: A picture in a card that is a control, in a sideways view

- **WHEN** a horizontal scroll view 200 wide holds a control around a box with a picture that fills it, in a column that
  stretches, in a `Flexible` or in a grid's `Flex(1)` column, on the web
- **THEN** the control and the picture are 200 wide, and the view has nothing to scroll

#### Scenario: A card in an adaptive child, in a sideways view

- **WHEN** a horizontal scroll view 200 wide holds an adaptive child, whose arm holds a watched control of several nodes around a box
  with a picture that fills it, alone, in a column that stretches or in a `Flexible`, on the web
- **THEN** the box and the picture are 200 wide, and the view has nothing to scroll

#### Scenario: A picture in a grid, in a sideways view

- **WHEN** a horizontal scroll view 200 wide holds a grid that fills, with a picture that fills in each of two `Flex(1)` columns, or
  with a label in an `Auto` column and such a picture in a `Flex(1)` one, on the web
- **THEN** each of the two is 100 wide and the view has nothing to scroll, or the picture is as wide as the browser makes one and
  the view scrolls to its end

#### Scenario: Shares in a sideways view

- **WHEN** the same view holds a row of two `Flexible` children that take 180 and 60
- **THEN** the content is 240 wide and the view scrolls by 40

#### Scenario: A view inside a row

- **WHEN** a row 342 wide holds such a view, over eight chips that take 616
- **THEN** the view is 342 wide and scrolls by 274

#### Scenario: A least width stated by what a component draws

- **WHEN** a view 400 wide that fills its viewport holds a component whose box fills its width and states a `MinWidth` of 300,
  around a text of sixty words, on the web
- **THEN** the box is 400 wide, the text takes several lines, and there is nothing to scroll, and in a view 200 wide the box is
  300 wide and the view scrolls by 100

#### Scenario: A least width in a row that takes its width from it

- **WHEN** a view 400 wide that fills its viewport holds a row that states no width, over a component whose box fills its width
  and states a `MinWidth` of 300 around content 900 wide, and a text after it, on the web
- **THEN** the box is 900 wide, the text is after it, and the view scrolls to the end of the text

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

### Requirement: What moves in the page stands where it was scrolled to

When a list reorders its keyed items, every scroller in an item that moves SHALL stand where it stood, on the web as on
Photon, on both axes and whichever way the page reads. A windowed list that moves SHALL show the rows at its offset, with no
scroll from the reader. It SHALL hold in a browser that moves an element whole and in one that takes it out and puts it in
again. A layer that fades out as it leaves SHALL stand where it was scrolled to while it does.

#### Scenario: Lists that change places

- **WHEN** three keyed `ListView`s of 500 rows are scrolled to 1000, 1100 and 1200, and the last becomes the first
- **THEN** each stands where it stood and shows the rows it showed, in Chromium, Firefox and WebKit

#### Scenario: A view inside the item that moves

- **WHEN** each keyed item is a box that holds a title and a scroll view, and the items change order
- **THEN** each view stands where it stood

#### Scenario: Sideways, where the page reads right to left

- **WHEN** three keyed views that scroll sideways are scrolled in a page that reads right to left, and change order
- **THEN** each stands where it stood

#### Scenario: A page around the list

- **WHEN** a page scrolled to 1500 holds a list that, in one build, replaces an item 2400 high and moves another whose own
  view is scrolled to 300
- **THEN** the page stands at 1500 and the view at 300

#### Scenario: A scroller shown as the list is reordered

- **WHEN** a scroller at 300 is in an element that is not shown, and one build shows it and reorders a list elsewhere
- **THEN** the scroller stands at 300

#### Scenario: Lines above what a reader looks at

- **WHEN** a build adds a line above what is in view in a scroller of the app's own, and reorders a list elsewhere
- **THEN** the scroller stands where the browser puts it when no list is reordered

#### Scenario: A reader who did not wait for the code

- **WHEN** a reader scrolls a view of the server's page before the runtime runs, and the list reorders after
- **THEN** the view stands where the reader left it

#### Scenario: A dialog scrolled to its foot

- **WHEN** a dialog whose content is scrolled to 320 is closed
- **THEN** the content stands at 320 while the dialog fades out

### Requirement: A scroll view stands where it is asked to once what it holds is there

A scroll view whose `Offset`, or whose `Request`, is past the end of what it holds SHALL stand there as soon as what it holds
reaches it, while a `LayoutBuilder` inside it has not built or a custom layout inside it was not laid out, on the web as on
Photon. A reader who scrolls it before that SHALL be left where they went. Once everything it holds is there it SHALL
stand at the end, and stay there when more comes.

#### Scenario: A view over what a builder builds

- **WHEN** a scroll view 200 high with an `Offset` of 500 holds a `LayoutBuilder` that builds a box 2400 high
- **THEN** it opens at 500

#### Scenario: The first request of a view over what a builder builds

- **WHEN** the same view has no `Offset` and a `Request` for 500
- **THEN** it stands at 500

#### Scenario: A builder inside a builder

- **WHEN** what the builder builds is a box 300 high over a second builder, which builds one 2400 high
- **THEN** the view opens at 500

#### Scenario: A custom layout

- **WHEN** the view holds a `CustomMultiChildLayout` that takes the height of its one child, 2400
- **THEN** the view opens at 500

#### Scenario: A request for the end of what grows with it

- **WHEN** a custom layout grows from 300 to 2400 in the build that asks its view for 2200
- **THEN** the view stands at 2200

#### Scenario: Everything is there and it is not enough

- **WHEN** the builder builds a box 400 high, and one 2400 high at the next build
- **THEN** the view stands at 200 after both

#### Scenario: A reader who does not wait

- **WHEN** the view holds a box 300 high over the builder, and the reader scrolls to 40 before the builder built
- **THEN** it stands at 40

### Requirement: A node reports when its child is on screen

An `InView` SHALL report its child as on screen when the part of the child's area that shows is at least its `Threshold`,
and SHALL report each transition once. A child SHALL be taken for not on screen until it is, so one that mounts off screen
SHALL report nothing, and what was last reported SHALL stand while the child becomes another node. With a `Threshold` of 0 any
part that shows SHALL count, and a child that only touches what it is seen through SHALL NOT. A child that shows whole SHALL
reach a `Threshold` of 1. A child with no area SHALL be on screen where it stands, the edge included, whatever the `Threshold`
is. A child SHALL be seen where it is drawn, through its own transform and every one around it, and one that draws no box of
its own SHALL be what is drawn inside it. A `Threshold` under 0, over 1 or NaN SHALL be refused where it is written. The room of a child SHALL
be the window, and no more than any scroll view around the child, and each of them and the child SHALL be measured at the
size it is laid out at. A child larger than
its room SHALL be asked for that part of the most of itself the room can show, on each axis, so one taller than its room
SHALL count once it fills that part of the room's height, whatever part of the room's width it takes. A child that fits its
room SHALL be asked for its own part. A box that clips its content and does not scroll it SHALL leave the room as it is.
The answer SHALL follow the child's size, the size of each scroll view around it, the window's size and the `Threshold` as
each changes, and a change that leaves the answer as it was SHALL report nothing.

#### Scenario: A child that fits

- **WHEN** a child 200 tall enters a window 600 tall under an `InView` with a `Threshold` of 0.5, on the web and on Photon
- **THEN** it is not on screen with 90 of its pixels showing, and is with 110

#### Scenario: A child taller than two windows

- **WHEN** a child 1800 tall and 400 wide is scrolled through a window 1000 wide and 600 tall under an `InView` with a
  `Threshold` of 0.5, on the web and on Photon
- **THEN** it is not on screen with 290 pixels of it showing and is with 310, and scrolled to its end it is reported gone
  once, when less than half of the window shows it

#### Scenario: A threshold of one

- **WHEN** the same child is under a `Threshold` of 1
- **THEN** it is on screen when it fills the window

#### Scenario: A picture that loads

- **WHEN** a child is on screen and a picture in it loads and makes it 1800 tall, with 350 of its pixels in a window of 600
- **THEN** nothing is reported, and it is reported gone once when it fills less than half of the window

#### Scenario: An entrance around it

- **WHEN** a child 1800 tall is mounted under a `Threshold` of 1 inside an entrance that draws it smaller, at nothing or
  turned, and the entrance ends
- **THEN** it is on screen when it fills the window

#### Scenario: A window that is resized

- **WHEN** a child 1800 tall starts at 600 in a window 600 tall, and the window is made 1000 tall
- **THEN** it is not on screen with the 400 pixels that show, and is once 520 of them do

#### Scenario: A list in the page

- **WHEN** a child 900 tall is scrolled in a scroll view 300 tall
- **THEN** it is not on screen with 140 of its pixels showing, and is with 160

#### Scenario: A card in a list half out of the window

- **WHEN** a card 60 tall stands first in a scroll view 100 tall of which the window shows 30, under a `Threshold` of 0.8
- **THEN** it is not on screen, since half of it shows and its list has room for all of it

#### Scenario: A child that mounts off screen

- **WHEN** an `InView` mounts with its child under the window, on the web and on Photon
- **THEN** nothing is reported, `true` is reported once when it comes into the window, and `false` once when it leaves

#### Scenario: A child that becomes another node

- **WHEN** a child that was reported on screen becomes another node, there and then out of the window
- **THEN** nothing is reported the first time, and `false` once the second

#### Scenario: A section under one that fills the window

- **WHEN** a child starts where the window ends, under a `Threshold` of 0
- **THEN** nothing is reported until a part of it shows

#### Scenario: A mark at the end of a list

- **WHEN** a child with no height stands after the last row of a list
- **THEN** it is on screen once the list is scrolled to it, at any `Threshold`, and not while the list hides it

#### Scenario: A child drawn beside the window

- **WHEN** a transform draws a child out of the window that its layout is in, and is then taken away
- **THEN** nothing is reported before it is taken away, and `true` once after

#### Scenario: A child with no box of its own

- **WHEN** the child is another `InView` or an adaptive node, and a window crosses the width at which the node draws another arm
- **THEN** each is on screen as what is drawn inside it is, and another arm in the same place reports nothing

#### Scenario: A component inside that draws itself alone

- **WHEN** a component under an `InView` draws itself again as another element, with nothing around it drawn, and is scrolled away
- **THEN** `false` is reported once

#### Scenario: A percentage for a threshold

- **WHEN** an `InView` is written with a `Threshold` of 50
- **THEN** it is refused with the reason, and every other `InView` reports as it would

### Requirement: A handler brings a node into view

`GlobalKey.EnsureVisible` SHALL bring the node that carries the key into view, on the web and on Photon, moving every scroll view around
it, the innermost first, and the page. Each axis SHALL follow its own `ScrollAlignment`: `Start`, `Center` and `End` put the node there in
the room, as far as the content can scroll, and `Nearest`, which holds where the call names none, SHALL move the least that shows it and
nothing when it is in view. A horizontal `Start` is the reading start. A node larger than the room SHALL show its start for `Start` and
its end for `End`. A view SHALL move only along an axis a person can scroll it on, by its own points and in its own direction,
whichever way the boxes around it draw it: at another scale, turned or mirrored. A panel open over the page SHALL be read as it is drawn
there, and not as the boxes it was opened in are. A view drawn at no size SHALL stay. A table SHALL scroll its grid to a cell that holds
the node, and a cell of a pinned row or column SHALL move it on the other axis alone. The page's room SHALL end above the on-screen
keyboard, and SHALL hold nothing the window cuts, at the end of a page drawn upside down as at the start of an upright one.

#### Scenario: The next step of a form

- **WHEN** a handler shows a step 900 down a page in a window 600 high, and asks for its key with `vertical: ScrollAlignment.Start`
- **THEN** the step's top is at the top of the window, or as near as the page's end lets it be

#### Scenario: A node in view

- **WHEN** a handler asks for the key of a node that is whole in the window, with no alignment
- **THEN** nothing moves

#### Scenario: A tab in a strip

- **WHEN** a handler asks for a tab hidden by a horizontal scroll view that is itself in the window, with `horizontal: ScrollAlignment.Center`
- **THEN** the tab is in the middle of the strip, and the page around it has not moved

#### Scenario: A panel in a page

- **WHEN** the node is hidden by a vertical scroll view that is itself below the window
- **THEN** both move, and the node is in the window

#### Scenario: A row cut by a view that scrolls down

- **WHEN** the node starts past the right edge of a vertical scroll view, which cuts its content across
- **THEN** the view does not move across, since nobody could scroll it back

#### Scenario: A cell its table has scrolled past

- **WHEN** the node is in a cell the table built below the end of its window, and the table is whole on screen
- **THEN** the table scrolls until the cell is clear of its pinned bands, and the page does not move

#### Scenario: A scroll view drawn at half its size

- **WHEN** a node 2000 down a list drawn at half its size is asked for with `vertical: ScrollAlignment.Start`
- **THEN** the list scrolls by 2000 of its own points, and the node is at its start

#### Scenario: A scroll view drawn upside down

- **WHEN** a node 900 down a scroll view that a box around it turns by 180 degrees is asked for with `vertical: ScrollAlignment.Start`
- **THEN** the view scrolls by 900 and the node is at its start, which is its foot on screen, and the page shows it there

#### Scenario: A list in a panel opened from a box drawn at half its size

- **WHEN** a menu opened from a card drawn at half its size holds a list, and an option 900 down it is asked for with
  `vertical: ScrollAlignment.Start`
- **THEN** the list scrolls by 900, as one opened from an upright card does

#### Scenario: A page drawn upside down under a floating bar

- **WHEN** the scroll view that fills the window is turned by 180 degrees under a bar 70 high, and a node is asked for with
  `vertical: ScrollAlignment.End`
- **THEN** the node's top is 70 below the top of the window

#### Scenario: The keyboard is up

- **WHEN** a person types on a phone, and a handler asks for a node past the end of the window
- **THEN** the node is above the keyboard

### Requirement: What is pinned covers nothing of a node brought into view

The room a node is brought into SHALL start after the headers pinned over it: the bar that floats over the window for the outermost view that moves down, the page or a scroll view that fills it, and in each view
the pinned headers whose section holds the node, at the extent they keep once collapsed. A header pinned beside the node, in no
column the node is in, SHALL cover none of it. A node that stands in a pinned header SHALL move
the view until the header is pinned and no further, and one in a header that floats SHALL move only the views inside that header.

#### Scenario: A tab in a floating header

- **WHEN** a handler asks for a tab in a strip inside the page's floating header, with `vertical: ScrollAlignment.Center`
- **THEN** the strip shows the tab, and the page does not move

#### Scenario: Under a floating header

- **WHEN** a page with a floating header 64 high brings a node to its start
- **THEN** the node's top is 64 below the top of the window

#### Scenario: A scroll view that fills the window

- **WHEN** the same page is held by a scroll view as tall as the window, under the same floating header
- **THEN** the node's top is 64 below the top of the window

#### Scenario: Under a panel's own header

- **WHEN** a scroll view with a pinned header 40 high, in a page with that floating header, brings a node to its start
- **THEN** the node's top is 40 below the top of the scroll view

#### Scenario: Beside a bar as tall as the window

- **WHEN** a row holds a side bar pinned as tall as the window and a column with a pinned header 48 high, and a chapter of the
  column is brought to its start
- **THEN** the chapter's top is 48 below the top of the window

### Requirement: An ask to bring a node into view follows the write

The ask SHALL take effect after the write that follows it, so a node the same handler adds is the one shown, and at once when no write is
on its way. One made for a key no node carries yet SHALL wait for the write that places it. Of two asks of one key before a write the later
SHALL stand, and asks of different keys SHALL be answered in the order they were made, whichever tree of the page holds each, each from
where the ones before it leave the views. A key that two trees hold SHALL be answered while either holds it. The ask SHALL be answered
after the focus has moved. A scroll view that shows the node SHALL stay there, and not go on to an offset it was still to open at.

#### Scenario: Two nodes of one handler

- **WHEN** a handler asks for a step 900 down the page with `vertical: ScrollAlignment.Start`, and then for a tab in the page's pinned header
- **THEN** the page glides to the step, and the strip shows the tab

#### Scenario: A node the handler adds

- **WHEN** a handler asks for the key of a step that is not in the tree, and sets the state that adds it
- **THEN** the step is in view once it is written

#### Scenario: Nothing to write

- **WHEN** a handler asks for a node that is in the tree, and changes no state
- **THEN** it is brought into view

#### Scenario: A view that has not opened yet

- **WHEN** a scroll view waits for its content to open at 2000, and a handler asks for a row at 800 that is there
- **THEN** the view shows the row, and stays there once the rest of its content came

### Requirement: A node brought into view glides, unless motion is reduced

The move SHALL glide, and a person's own scrolling or a later ask SHALL interrupt it, one whose node is in view included. It SHALL go there at once when the person asked for less motion or the
call says `animated: false`. When what stands before the view's offset changes its size on the way, the glide SHALL go on to the
node, where it stands by then. So SHALL it when a reorder moves the view on the way.

#### Scenario: What is above the node grows on the way

- **WHEN** a scroll view that takes a correction of its offset glides from its start to a row 2100 points down, and what is above
  the row grows by 80 on the way
- **THEN** the glide goes on and comes to rest with the row at the view's start, at 2180, on the web and on Photon

#### Scenario: The view is reordered on the way

- **WHEN** a scroll view in a list glides to a node, and the list reorders its items
- **THEN** the view goes on to the node from where it was, in Safari and Firefox too, which forget the offset of what they move

#### Scenario: A wheel during the glide

- **WHEN** the page glides to a node further down, and the person turns the wheel up
- **THEN** the page goes up from where it stands, and not on to the node

#### Scenario: Reduced motion

- **WHEN** the person asked their system for less motion, and a handler brings a node into view
- **THEN** the node is there in the next frame, with none in between

### Requirement: A box measured in a scroll view moves nothing

On the web, measuring the room of a `LayoutBuilder` or of a custom layout SHALL leave every scroller around its box where it stands, on
both axes and whichever way the page reads, the page's own scroll included, as on Photon. It SHALL hold as a build is written and as the
box is resized, and no scroll view SHALL report a scroll for it. A box whose room changed SHALL still be built for the new one. A press that
goes down on a control SHALL reach it although the field it takes the focus from builds the page between its going down and its coming up.

#### Scenario: A form built again near its end

- **WHEN** a view 644 high at the end of a form holds a `LayoutBuilder` 332.4 high above what is on screen, and a control near the end builds
  the form again
- **THEN** the view stands where it stood, in Chromium, Firefox and WebKit, and reports no scroll

#### Scenario: A view inside another one

- **WHEN** the form is in a view inside another one, both at their ends
- **THEN** both stand where they stood

#### Scenario: A view that scrolls sideways

- **WHEN** a sideways view holds a builder 500 wide before what is on screen, and is built again at its end, in a page that reads from the
  left and in one that reads from the right
- **THEN** it stands where it stood, and so does a view around it that scrolls down

#### Scenario: The page itself

- **WHEN** the form is in no view, and the page is scrolled to its end, or near it with the builder in sight
- **THEN** the page stands where it stood

#### Scenario: A custom layout

- **WHEN** what stands before the control is a `CustomMultiChildLayout` that takes the height of its one child
- **THEN** the view stands where it stood

#### Scenario: The first press after typing

- **WHEN** a reader types in a field near the end, whose loss of the focus builds the form, and presses a control once
- **THEN** the control is pressed

#### Scenario: Another room

- **WHEN** the form at its end goes from 375 to 360 wide
- **THEN** the builder is told 360, and the view stands where it stood
