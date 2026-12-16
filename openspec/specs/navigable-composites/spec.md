# navigable-composites Specification

## Purpose
How a composite that keeps the focus on its one stop (a `Navigable`: a tree, a grid) lives beside a field
inside it: the field keeps the keys typed into it, and the composite takes the keyboard back when the field
closes, on the web as on Photon.

## Requirements

### Requirement: A key typed into a field inside a composite is the field's

A key typed into a text field inside a `Navigable` (an arrow, Home, End, a letter) SHALL reach the field alone: the
composite SHALL neither move nor search on it, on the web as on Photon. A press inside such a field SHALL put the
caret where it pressed and leave the keyboard in the field.

#### Scenario: Typing in a tree's rename field

- **WHEN** a text field inside a tree has the keyboard and the person types `a` and presses ArrowLeft
- **THEN** the field holds the `a` with its caret moved left, and the tree's active item did not move

### Requirement: A composite takes the keyboard back on request

A `Navigable` wrapped in a `Focus` whose node is asked with `RequestFocus()` SHALL take the keyboard to its one
stop after the next write, on the web as on Photon. A composite mounted with a node nobody asked SHALL take
nothing. The composite's own version counter is gone: the request is the node's.

#### Scenario: A field inside the tree closes by Enter

- **WHEN** a field inside a tree has the keyboard, and the tree is built again without the field after its
  handler called `RequestFocus()` on the node of the `Focus` around the tree's `Navigable`
- **THEN** the tree's one stop has the keyboard

#### Scenario: A tree mounted

- **WHEN** a tree is built for the first time, its `Focus` holding a node nobody asked
- **THEN** the keyboard stays where it was
