# Code editor

## ADDED Requirements

### Requirement: The view follows the caret in the frame after the key

When a key, a command or a search moves the caret out of view in a browser, the code SHALL be scrolled to it as soon as the
page is written, and the frame that follows SHALL show the caret and the lines around it, whatever the length of the file. A
scroll asked for with the move SHALL be applied first. The caret SHALL be brought into view once per move, so a reader who
scrolls right after it stays where they scrolled to.

#### Scenario: A jump to the end of a file

- **WHEN** a person at the top of a file of 100,000 lines presses the key that goes to its end
- **THEN** the next frame shows the last lines and the caret on them

#### Scenario: A line centred with the caret on it

- **WHEN** a page moves the caret to a line and asks for that line in the middle of the view
- **THEN** the line stands in the middle, and is not moved again

#### Scenario: A reader who scrolls right after a key

- **WHEN** a person presses a key and turns the wheel within 50 ms
- **THEN** the view stays where the wheel took it
