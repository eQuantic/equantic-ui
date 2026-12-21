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
