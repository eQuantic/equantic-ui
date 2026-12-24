## ADDED Requirements

### Requirement: A word wider than its text is broken inside it

On every target a word wider than the text it stands in SHALL be broken inside it, on as many lines as it takes and on the
line it starts, in a plain text, a heading and a text with runs alike, and the text SHALL be as tall as the lines drawn. A
text SHALL be no wider than what holds it. A word that fits SHALL stay whole, a line limit SHALL hold, and a text that keeps
one line SHALL end in its ellipsis at the edge of its box. A link broken over lines SHALL stay one stop and be heard whole.

#### Scenario: A long word in a narrow column

- **WHEN** "Datenschutzerklärungsformularübersicht" stands in the display role in a column 342 wide, stretched or not, as a
  text, as a heading of level 2, or as a link in a sentence
- **THEN** it is drawn over more than one line, all of it inside the column, and what stands under it starts below its last
  line

#### Scenario: Before the page's script runs

- **WHEN** a page whose heading holds such a word is drawn from the server's HTML with no script, and again once it hydrated
- **THEN** the word is broken alike

#### Scenario: A short word beside a long sentence

- **WHEN** a row holds the text "Total" and a sentence longer than the row
- **THEN** "Total" is on one line

#### Scenario: A line limit

- **WHEN** a text of at most two lines starts with such a word
- **THEN** it is two lines tall and nothing of it is outside its box
