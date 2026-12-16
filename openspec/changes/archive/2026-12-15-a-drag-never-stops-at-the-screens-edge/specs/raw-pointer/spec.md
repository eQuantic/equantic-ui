## ADDED Requirements

### Requirement: Every pointer event says how far the pointer moved

A `PointerEvent` SHALL carry `Delta`: on a move or a hover, how far the same pointer moved since its previous event, in dp. On a down, an up, a cancel and a scroll it SHALL be zero. A listener and a gesture recognizer SHALL read the same `Delta` for the same platform event. Each target SHALL compute it from the positions it reports, so that while the pointer is held the deltas add up to the held position.

#### Scenario: A drag in three moves

- **WHEN** a mouse presses at (10, 6) in a listener's box, then moves to (14, 6), then to (14, 1), and releases there
- **THEN** the down's `Delta` is (0, 0), the first move's is (4, 0), the second move's is (0, -5) and the up's is (0, 0)

### Requirement: A listener holds the pointer for a drag

A `Listener` whose `HoldsPointer` is set SHALL hold a mouse press that went down on it once the press travels past `Touch.PressCancelSlop` from its down, until the press ends. While the press is held:
- the cursor SHALL be hidden;
- the moves SHALL keep coming whatever the screen's edge;
- each move's `Position` SHALL be where the pointer would be had the screen no edge (where the hold began plus every move since), and its `Delta` the motion since the previous event.

When the hold ends, the cursor SHALL show again where the hold began. A finger and a pen SHALL never be held, and a press that travels no farther than the slop SHALL never be held. Each target holds the pointer by its own mechanism:
- the browser through its pointer lock;
- Windows by parking the hidden cursor and warping it back after each move;
- macOS by detaching the cursor from the mouse.

A browser that refuses the lock SHALL leave the drag unheld, with its deltas.

#### Scenario: An orbit dragged past the screen's edge keeps turning

- **WHEN** a mouse presses on a holding listener and moves to the left by more than the distance to the screen's edge, then releases
- **THEN** the listener's moves add up to the whole travel, its last position is left of the screen's edge, and the cursor shows again where the hold began

#### Scenario: A click on a holding listener

- **WHEN** a mouse presses on a holding listener and releases without moving past the slop
- **THEN** the pointer is never held, and the cursor never hides

#### Scenario: A finger on a holding listener

- **WHEN** a finger presses on a holding listener and drags past the slop
- **THEN** the pointer is not held, and the listener hears the finger's own positions

### Requirement: Escape ends a held drag as a cancel

While a listener holds the pointer, Escape, or the system taking the pointer away (the window losing it, the browser leaving its lock), SHALL end the hold, and every listener that followed the press SHALL hear `OnPointerCancel` and nothing more of that press. On Photon, Escape SHALL be taken by the hold before any key binding.

#### Scenario: Escape during an orbit

- **WHEN** a mouse drags on a holding listener past the slop, Escape is pressed, and the button is then released
- **THEN** the listener hears a cancel after its moves and no up, and the cursor shows again where the hold began
