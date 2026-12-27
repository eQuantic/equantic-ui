# Spec delta

## ADDED Requirements

### Requirement: A line wider than the view is drawn whole and scrolls sideways

A `CodeEditor`, a `CodeBlock` and each side of a `CodeDiff` SHALL draw every run of a line wider than their view whole,
never cut with an ellipsis, and SHALL scroll sideways as far as the line's last character, on the web and on Photon. A
folded header's marker SHALL count as part of its line.

#### Scenario: A line of several runs

- **WHEN** an editor 700 wide holds a line of a hundred characters whose tokens are drawn in several colours
- **THEN** each of its runs is drawn whole, and the code scrolls until the line's last character is in the view

#### Scenario: A line of one run

- **WHEN** the line is one comment, drawn as one run
- **THEN** it is drawn whole, and the code scrolls until its last character is in the view

#### Scenario: A folded header that is the widest line

- **WHEN** the widest line is a folded region's header, with its marker after its text
- **THEN** the text and the marker are drawn whole, and the code scrolls to the marker's end
