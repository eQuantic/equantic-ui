## ADDED Requirements

### Requirement: A row that stays in view keeps what is drawn for it

On the web, a scroll of a `CodeDiff` that scrolls its code SHALL leave the elements of every row that stays among the rows it builds
as they are, on both sides, in the code and in the gutters.

#### Scenario: A notch of the wheel

- **WHEN** a diff of two files of 2,000 lines, no run of them folded, is scrolled by three rows
- **THEN** the rows still in view and their numbers are the elements they were, on both sides
