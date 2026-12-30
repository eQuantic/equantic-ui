## ADDED Requirements

### Requirement: A text of a stated number of lines draws their ink whole

A text whose lines fit the number it states SHALL draw the ink of its first and its last line as the same text with no limit does,
on every target, where the style's line is tighter than the font. A text cut at its last line SHALL end in its ellipsis, SHALL draw
nothing of the line after it, and its box SHALL be as tall as the lines it states. On the web a text of several lines is cut past
its box by half its line less 0.475 of its size, from 0 to 0.15 of it, written worked out; where the browser has no such margin the
cut stands at the box.

#### Scenario: A tight heading of two lines

- **WHEN** a text of 56 on a line of 59.4 whose second line is "gjpq" states 2 lines, or 8
- **THEN** in Chromium and Firefox its tails are drawn as with no limit, to a pixel, and its box is as tall as its two lines

#### Scenario: One line

- **WHEN** the same style draws "Égjpq" in one line
- **THEN** every row of its ink is drawn

#### Scenario: A text cut at its last line

- **WHEN** three lines of a text that states 2 are drawn on a line of 1 to 1.4 of its size, the third of capitals
- **THEN** no ink stands under the second line's

#### Scenario: A text that inherits its type

- **WHEN** a text of 2 lines at most stands in a box whose states change the type it hands down, and names no type of its own
- **THEN** on the web it says itself how far past its box it is cut, for the type the box is in at rest, since no role's class is on it
