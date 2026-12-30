# scrolling

## MODIFIED Requirements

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
