# scrolling Specification

## Purpose
How the wheel and the trackpad reach a scroller on Photon: on the axis they move, with the platform's
conventions for a wheel that only moves one way.

## Requirements

### Requirement: A wheel and a trackpad move a scroller on the axis they move

On Photon a trackpad's horizontal movement and a mouse's horizontal wheel SHALL reach the scroller
under the pointer on the horizontal axis, on macOS and on Windows. Shift with a vertical wheel SHALL
scroll horizontally on Windows, as the platform leaves that to the app; macOS already turns it into a
horizontal movement. A vertical wheel over a scroller that only scrolls horizontally SHALL move it
sideways, as it does today.

#### Scenario: A horizontal swipe on a Mac trackpad

- **WHEN** a trackpad swipes left over a horizontal scroll view on macOS
- **THEN** the scroll view moves right by the swipe's distance

#### Scenario: The tilt wheel on Windows

- **WHEN** a mouse wheel tilts right over a horizontal scroll view on Windows
- **THEN** the scroll view moves right

#### Scenario: Shift and the wheel on Windows

- **WHEN** the wheel moves down with Shift held over a horizontal scroll view on Windows
- **THEN** the scroll view moves right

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
header SHALL be a band above a pinned one. Its focus stops, its shortcuts and its live regions SHALL keep their place
in the document: Tab SHALL reach the header where it stands among its siblings, of two bindings of one chord the later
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
