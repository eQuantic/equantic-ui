# design-engine Delta

## ADDED Requirements

### Requirement: An element of a list goes with the comments that describe it

Every edit of a list, `[ … ]` or an initializer's `{ … }`, SHALL treat as part of an element the comments on the lines
directly above it, a comment beside it on its line, and the comment that ends its line. A removal SHALL take them with the
element, a move SHALL carry them, re-indented to where the element lands, and neither SHALL change a comment of another
element. A comment SHALL stay where it is when a blank line sets it apart from the element, when it is above or at the end
of a line that several elements share, and when it is on the opening bracket's line. A preprocessor directive SHALL never
be taken or carried. An insertion SHALL go before the comments of the element it is put before, and after the comment that
ends the line of the element it is put after. The origin a move answers SHALL name the element alone.

#### Scenario: A removal between two commented elements

- **WHEN** an element with a comment above it and one at the end of its line is removed from a list whose next element has
  a comment above it
- **THEN** both of its comments go with it
- **AND** the next element keeps its own

#### Scenario: A move to another list

- **WHEN** a commented element is moved into the list of another container
- **THEN** its comments are written with it, at the depth of that list
- **AND** the origin answered covers the element and none of its comments

#### Scenario: A comment set apart

- **WHEN** an element is removed, and the comment above it is separated from it by a blank line
- **THEN** the comment stays

### Requirement: An edit of a list keeps the shape the file has

A list written on one line SHALL stay on one line, unless the element put into it has a comment that needs a line of its
own. A line break an edit writes SHALL be the one the file uses where the list is written.

#### Scenario: A commented element joins a list written on one line

- **WHEN** an element whose line ends with a `//` comment is moved into `[Text("a"), Text("b")]`
- **THEN** it is written on a line of its own, and the list still compiles

#### Scenario: A file whose lines end with a carriage return and a line feed

- **WHEN** a node is inserted into a list of such a file
- **THEN** the line it adds ends the same way
