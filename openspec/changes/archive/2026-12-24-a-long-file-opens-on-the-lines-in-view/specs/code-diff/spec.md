## ADDED Requirements

### Requirement: A long diff opens on the rows a view can show

A `CodeDiff` that scrolls its code SHALL build, on its first frame and in the page a server writes, the rows a view as tall as
its fixed `Height`, its `MaxHeight` or 4,320 dp could show, on each side, however many the comparison has.

#### Scenario: A long file with its unchanged lines in view

- **WHEN** a diff of two files of 10,000 lines, no run of them folded, fills an 800 by 600 window
- **THEN** its first frame builds as many rows as that of files of 1,000 lines

#### Scenario: A diff kept under a tab

- **WHEN** a person scrolls a diff the app keeps, the app shows another tab in its place, and then the diff again
- **THEN** its new view stands at the top, and its first frame holds the rows there
