## ADDED Requirements

### Requirement: What leaves its section in the browser keeps what the section says

The browser draws two things outside the place they stand in, under the document's body: a layer that plays its exit,
and the copy of a carried item. Each SHALL keep what the sections above its place say until it is gone: the reading
direction, as the `dir` attribute, so a glyph turned by the direction and a shift across follow it too, the faces, the
ink and the steps of the spacing scale. They SHALL be read before the layer leaves its place.

#### Scenario: A dialog closes inside a section that reads right to left

- **WHEN** a dialog inside `Directionality(RightToLeft, …)`, on a page that reads left to right, closes and plays its exit
- **THEN** the layer that plays it says `dir="rtl"`, and it is drawn in the section's faces, ink and spacing until it is
  removed

#### Scenario: An item is carried inside a section that reads right to left

- **WHEN** an item of a sortable list inside `Directionality(RightToLeft, …)` is picked up by a pointer
- **THEN** the copy that follows the pointer says `dir="rtl"`, and a glyph in it that turns with the direction points as
  it did in the item

#### Scenario: An item is carried inside markup that leaves its direction to the browser

- **WHEN** an item inside an `HtmlElement` whose `Dir` is `auto`, and whose text reads right to left, is picked up by a
  pointer
- **THEN** the copy that follows the pointer is laid out right to left

## MODIFIED Requirements

### Requirement: A dirty element in the browser lowers its own subtree

In the browser, a render that only the page's element owners asked for (a nested component's state change)
SHALL lower only the components that built, each with what it was lowered with and with what its parents did
to its root done again, and SHALL patch only the DOM those components drew. The DOM it leaves SHALL be the DOM
a whole-page lowering leaves. A component whose lowering a parent read or walked into SHALL be lowered with the
nearest component above it that nothing reached into, and the page SHALL lower whole when none is left. What a
parent writes on the component's root by a rule that reads that root alone (only where it says nothing itself, or
in the place of what it says) SHALL be decided again on the new root, in its place among what the other parents did,
and SHALL NOT take the component out of what is lowered alone. The shortcuts the components lowered declared SHALL replace the ones they declared before,
and every other binding SHALL stay.

#### Scenario: One component changes its state

- **WHEN** a page holds two counters and one of them changes its state
- **THEN** one component is lowered, and the page's DOM is the DOM a whole lowering of the page leaves

#### Scenario: A parent acted on the component's root

- **WHEN** a counter inside a presence changes its state
- **THEN** one component is lowered, its element carries the presence's motion class and exit marker, and
  the DOM is the DOM a whole lowering leaves

#### Scenario: A parent read what the component lowered to

- **WHEN** a counter wrapped by a shortcut changes its state
- **THEN** the page lowers whole, and the DOM is the DOM a whole lowering leaves

#### Scenario: A component and one inside it change their state

- **WHEN** a component and a counter it holds both change their state before the render
- **THEN** the outer component's subtree is lowered once, both show their new state, and the DOM is the DOM
  a whole lowering leaves

#### Scenario: Shortcuts outside the lowered components

- **WHEN** a page declares a shortcut beside a counter, and the counter changes its state
- **THEN** one component is lowered and the shortcut is still live

#### Scenario: The component's own direction goes inside a section

- **WHEN** a component inside `Directionality(RightToLeft, …)` whose root said `dir="ltr"` changes its state and says no
  direction any more
- **THEN** one component is lowered, its element says `dir="rtl"`, and the DOM is the DOM a whole lowering leaves

#### Scenario: The component gains a direction of its own inside a section

- **WHEN** a component inside `Directionality(RightToLeft, …)` that said no direction changes its state and reads left to
  right in a subtree of its own at its root
- **THEN** one component is lowered, and its element says `dir="ltr"`

#### Scenario: A sorted item stops being a button

- **WHEN** a component that is the child of a `SortableItem` or of a `DragItem` changes its state, and its root goes from a
  pressable to a row
- **THEN** one component is lowered, and its element is a Tab stop and takes the pointer, with no class that lets the
  pointer through

#### Scenario: A sorted item that is bookmarked

- **WHEN** a component that is the child of a `SortableItem` with a `Bookmark` changes its state
- **THEN** one component is lowered, and the DOM is the DOM a whole lowering leaves, the order of its classes included

#### Scenario: What a named list holds says its own role

- **WHEN** a component that is the child of a `Sortable` or of a `DropZone` with a label changes its state, and its root
  gains a role, or loses the one it had
- **THEN** one component is lowered, and its element carries its own role, or is the group the label names
