## ADDED Requirements

### Requirement: What a page says once is not left on it

On the web, a move of a spreadsheet and a step of a keyboard's carry SHALL be said through a polite live region that holds
the words only while they are said: half a second after the last words are written the region SHALL be empty, so a reader
who walks the page meets none of them.

#### Scenario: A step of a carry

- **WHEN** the reader hears that a carried item is at position 2 of 4, and half a second passes
- **THEN** the page's live region is empty

#### Scenario: Two steps in a row

- **WHEN** a second step is said 400 milliseconds after the first
- **THEN** the region holds the second step for its own half second
