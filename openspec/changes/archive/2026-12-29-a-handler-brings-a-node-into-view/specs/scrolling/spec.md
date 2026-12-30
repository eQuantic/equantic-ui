## ADDED Requirements

### Requirement: A handler brings a node into view

`GlobalKey.EnsureVisible` SHALL bring the node that carries the key into view, on the web and on Photon, moving every scroll view around
it, the innermost first, and the page. Each axis SHALL follow its own `ScrollAlignment`: `Start`, `Center` and `End` put the node there in
the room, as far as the content can scroll, and `Nearest`, which holds where the call names none, SHALL move the least that shows it and
nothing when it is in view. A horizontal `Start` is the reading start. A node larger than the room SHALL show its start for `Start` and
its end for `End`. A view SHALL move only along an axis a person can scroll it on, by its own points where it is drawn at another
scale. A table SHALL scroll its grid to a cell that holds the node, and a cell of a pinned row or column SHALL move it on the other axis
alone. The page's room SHALL end above the on-screen keyboard.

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
