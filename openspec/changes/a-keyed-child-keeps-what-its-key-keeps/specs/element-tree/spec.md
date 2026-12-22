# Spec delta

## ADDED Requirements

### Requirement: A key that comes back as another element is replaced once, at its new place

When a rebuild lowers a keyed child of the web to an element of another tag, the browser SHALL replace that child's
element once, and the parent SHALL hold exactly the new list's children, in the new list's order, whatever else the
rebuild moved, inserted or removed. Every other keyed child SHALL keep its element.

#### Scenario: The list reorders in the same rebuild

- **WHEN** a parent of spans keyed A, B, C, D and E is rebuilt as A, C, B, D, E, with C now a `section`
- **THEN** it holds a span, a section, a span, a span and a span, and A, B, D and E are the elements they were

#### Scenario: An item is inserted before the key

- **WHEN** a parent of spans keyed A, C and E is rebuilt as a `b` keyed N, a `section` keyed C and an `i` keyed M
- **THEN** it holds the `b`, the `section` and the `i`, in that order

### Requirement: Siblings that repeat a key are matched one to one

When siblings of the web share a key, a rebuild SHALL match each old one to one new one at most, SHALL remove each old
one left without a new one, and SHALL insert each new one left without an old one, so the parent SHALL hold exactly the
new list's children, in the new list's order. The children the two lists begin with alike, and then those they end with
alike, SHALL be matched by place. Of the rest, those that share a key SHALL be matched in order: the first old one to the
first new one, the second to the second, and so on.

#### Scenario: Two siblings of one key move together

- **WHEN** a parent of children keyed T, T and A is rebuilt as A, T, T
- **THEN** it holds three children, the A it had and then the two T's it had, in the order they had

#### Scenario: One of two siblings of one key goes

- **WHEN** a parent of children keyed T, T and A is rebuilt as B, T, C
- **THEN** it holds three children, and the T is the first of the two it had

#### Scenario: One of two siblings of one key goes, before what both lists end with

- **WHEN** a parent of children keyed T, T and A is rebuilt as B, T, A
- **THEN** it holds three children, the A it had and before it the T that stood before it

### Requirement: A keyed child of a container that wraps it keeps its element across a reorder

Where the web lowers each child of a container inside an element of the container's own, a layer of a `Stack` in its cell
and a `LayoutId` of a custom layout in its wrapper, that element SHALL carry the child's key, on the server and in the
browser alike, so a rebuild that reorders the keyed children SHALL keep each child's element. A `LayoutId`'s wrapper SHALL
carry its bookmark too. The key SHALL be the one the child the container was handed carries: a key that a component's
build gives its own root SHALL stay on that root alone.

#### Scenario: A layer that keys its own root

- **WHEN** a stack's layer is a component of no key whose build returns a node keyed `c`
- **THEN** the layer's cell carries no key, and the element of that node carries `c`

#### Scenario: The layers of a stack rotate

- **WHEN** a stack of three keyed layers is rebuilt with its layers rotated
- **THEN** each layer is the element it was, in the layers' new order

#### Scenario: The children of a custom layout rotate

- **WHEN** a `CustomMultiChildLayout` of three keyed `LayoutId`s is rebuilt with its children rotated
- **THEN** each child is the element it was, in the children's new order
