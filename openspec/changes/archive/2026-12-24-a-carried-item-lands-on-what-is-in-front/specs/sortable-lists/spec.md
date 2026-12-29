## ADDED Requirements

### Requirement: An item put in order lands on what a press there would reach

The list an item carried by a pointer is offered to SHALL be found as a drop zone's is (`drop-zones`, "A carried item lands
on what a press there would reach"): what stands over a list and draws or answers at the pointer SHALL keep the item from
it, and what the list itself holds SHALL NOT.

#### Scenario: A bar over a column

- **WHEN** a painted bar that is no part of column `done` is drawn over it, and card `a` is released with the pointer over
  the bar
- **THEN** no `OnDropped` runs, and `done`'s `OnHovered` received no place there

#### Scenario: A card over a card

- **WHEN** card `a` is released with the pointer over another card of column `done`
- **THEN** `done`'s `OnDropped` receives the drop

## MODIFIED Requirements

### Requirement: Photon carries an item as the web does

The Photon host SHALL carry a `SortableItem` by the same rules the web does: picked up by a mouse or a pen
that travels more than 5 px and by a finger held still for 250 ms, dimmed in place under a copy that follows
the pointer and leans with its speed (upright when the person asked for less motion), placed by the same
arithmetic, with the same guard, hover reports, drop and Escape; the scroll view of the list under the
pointer SHALL scroll near its edge, under a header pinned or drawn over it too, which takes no drop, and not behind a
dialog; past the edge of its own list's scroll view the item SHALL go on scrolling that one, and not a page around it,
unless a list which may take the item lies at the pointer, under what covers it, whose scroll view it is then; no
scroll view that holds no list which may take the item SHALL scroll; and the place SHALL count the items scrolled out of
sight. The keyboard
SHALL carry an item as on the web, and the focus SHALL follow the dropped item. Each step of a keyboard's carry
SHALL be said through the polite live region of the list the item was picked up from, in that list's words, which
the macOS and iOS shells post as an announcement and the Android shell reads from the list's node, marked live while
it holds words.

#### Scenario: A card carried to the other column on Photon

- **WHEN** a board on Photon holds columns `todo` (`a1`, `a2`, `a3`) and `doing` (`b1`, `b2`) of one group, and
  a mouse presses `a1`, travels and releases it between `b1` and `b2`
- **THEN** `doing`'s `OnDropped` receives `SortDrop("a1", "todo", "doing", 1)`, `doing`'s `OnHovered` last
  received `null`, and `a1`'s press handler did not run

#### Scenario: The column scrolls under the card

- **WHEN** column `doing` scrolls, holds eight cards, and the pointer carrying `a1` rests near the bottom edge of
  its scroll view for half a second before the release
- **THEN** the column scrolled, and the drop's `Index` counts the cards scrolled out of sight above the pointer

#### Scenario: Past the foot of a column in a page that scrolls

- **WHEN** a column scrolls inside a page that scrolls too, and a card of it is held just below the column's foot, near the
  page's
- **THEN** the column goes on scrolling, and the page stays where it is

#### Scenario: Photon says a keyboard's steps

- **WHEN** a list on Photon labelled `To do` holds `a`, `b` and `c`, and the person picks `a` up with Space, presses
  ArrowDown and Space, a second apart
- **THEN** the host's announcements say in turn that `a` was picked up at position 1 of 3 in To do, that it is at
  position 2 of 3 in To do, and that it was dropped at position 2 of 3 in To do, and the list's semantic node is a
  polite live region holding the last of them
