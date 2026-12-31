## MODIFIED Requirements

### Requirement: A dirty element in the browser lowers its own subtree

In the browser, a render that only the page's element owners asked for (a nested component's state change)
SHALL lower only the components that built, each with what it was lowered with and with what its parents did
to its root done again, and SHALL patch only the DOM those components drew. The DOM it leaves SHALL be the DOM
a whole-page lowering leaves. A component whose lowering a parent read or walked into SHALL be lowered with the
nearest component above it that nothing reached into, and the page SHALL lower whole when none is left, or when a
component lowered alone leaves another label or another control to be named to what stands above it. What a
parent writes on the component's root by a rule that reads that root alone (only where it says nothing itself, or
in the place of what it says) SHALL be decided again on the new root, in its place among what the other parents did,
and SHALL NOT take the component out of what is lowered alone. What a node decides from one thing about all it holds,
however deep (whether a Tab stop is in it, whether a control nobody can use is, whether it holds one control and nothing else),
SHALL be asked of the component again once it is lowered alone: while it answers as it did, and the node writes nothing into
it, it SHALL stay lowered alone, and when it answers another way the page SHALL lower whole. The shortcuts the components lowered declared SHALL replace the ones they declared before,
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

#### Scenario: A field that appears beside a label

- **WHEN** a component beside a label changes its state and draws a text field for the first time
- **THEN** the field is named by the label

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

#### Scenario: The only stop in a scroll view goes

- **WHEN** a component in a scroll view, in a box or not, draws a button, and then a text
- **THEN** the scroll view takes `tabindex="0"`, so the keyboard still reaches it, and gives it back once the button is drawn
  again

#### Scenario: A component that answers as it did

- **WHEN** a component in a scroll view changes from one button to another, or, after a button the scroll view holds already,
  from a text to a button
- **THEN** one component is lowered, and the DOM is the DOM a whole lowering leaves

#### Scenario: A button that comes to stand in a pressable

- **WHEN** a component in a pressable draws a text, and then a button
- **THEN** the pressable is a `button` around the text and a `span` around the button, and no `button` is inside another

#### Scenario: A stop that comes to stand in code

- **WHEN** a component in a code surface draws a text, and then a button
- **THEN** the button is written `tabindex="-1"`, as every stop in the code is

#### Scenario: Every kind of node

- **WHEN** each kind the vocabulary declares that may hold a component is drawn around one that draws, one after another, a
  text, a button, a field, a press around a button, two buttons, a disabled button, a box that fills, a button in a node that
  draws no box, a button as wide as its room and a checkbox, by itself or through a component of its own
- **THEN** after each change the DOM is the DOM a whole lowering leaves, whether the component stood in the last render or not
