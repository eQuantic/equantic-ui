## ADDED Requirements

### Requirement: A handler brings a node into view

`GlobalKey.EnsureVisible` SHALL bring the node that carries the key into view, on the web and on Photon, moving every scroll view around
it, the innermost first, and the page. Each axis SHALL follow its own `ScrollAlignment`: `Start`, `Center` and `End` put the node there in
the room, as far as the content can scroll, and `Nearest`, which holds where the call names none, SHALL move the least that shows it and
nothing when it is in view. A horizontal `Start` is the reading start. A node larger than the room SHALL show its start for `Start` and
its end for `End`. A view SHALL move only along an axis a person can scroll it on.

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

### Requirement: What is pinned covers nothing of a node brought into view

The room a node is brought into SHALL start after the headers pinned over it: the bar that floats over the window for the outermost view that moves down, the page or a scroll view that fills it, and in each view
the pinned headers whose section holds the node, at the extent they keep once collapsed.

#### Scenario: Under a floating header

- **WHEN** a page with a floating header 64 high brings a node to its start
- **THEN** the node's top is 64 below the top of the window

#### Scenario: A scroll view that fills the window

- **WHEN** the same page is held by a scroll view as tall as the window, under the same floating header
- **THEN** the node's top is 64 below the top of the window

#### Scenario: Under a panel's own header

- **WHEN** a scroll view with a pinned header 40 high, in a page with that floating header, brings a node to its start
- **THEN** the node's top is 40 below the top of the scroll view

### Requirement: An ask to bring a node into view follows the write

The ask SHALL take effect after the write that follows it, so a node the same handler adds is the one shown, and at once when no write is
on its way. One made for a key no node carries yet SHALL wait for the write that places it. Of two asks of one key before a write the later
SHALL stand, and asks of different keys SHALL be answered in the order they were made. The ask SHALL be answered after the focus has moved.

#### Scenario: A node the handler adds

- **WHEN** a handler asks for the key of a step that is not in the tree, and sets the state that adds it
- **THEN** the step is in view once it is written

#### Scenario: Nothing to write

- **WHEN** a handler asks for a node that is in the tree, and changes no state
- **THEN** it is brought into view

### Requirement: A node brought into view glides, unless motion is reduced

The move SHALL glide, and a person's own scrolling or a later ask SHALL interrupt it, one whose node is in view included. It SHALL go there at once when the person asked for less motion or the
call says `animated: false`.

#### Scenario: Reduced motion

- **WHEN** the person asked their system for less motion, and a handler brings a node into view
- **THEN** the node is there in the next frame, with none in between
