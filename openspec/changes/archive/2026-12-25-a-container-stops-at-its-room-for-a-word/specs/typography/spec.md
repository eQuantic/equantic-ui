## ADDED Requirements

### Requirement: A container is no wider than its room for a word

On every target a container that takes the width of what it holds SHALL be no wider than the room it stands in when what is
wider is a word, and the word SHALL be broken inside it. A line whose items stand side by side SHALL keep a word that fits it
whole, and so SHALL a grid's column that is as wide as what it holds. A container of something meant to be wider than the
room, a box of a fixed width or what a scroll view scrolls to, SHALL be as wide as it.

#### Scenario: A container in a column that starts its children

- **WHEN** "Datenschutzerklärungsformularübersicht", in the display role, stands in a `Column`, a `Box` with padding and no
  width, a `Pressable`, or a `Stack`, centred or not, in a column 342 wide that starts its children
- **THEN** the container is no wider than 342 and the word is drawn over more than one line inside it

#### Scenario: Before the page's script runs

- **WHEN** a page with such a box is drawn from the server's HTML with no script, and again once it hydrated
- **THEN** the box stops at its column alike

#### Scenario: A share of a row

- **WHEN** a row holds a block of 40 and a box with that word, in a `Flexible` or in a box 280 wide
- **THEN** the word is broken inside that share

#### Scenario: A short word beside a long sentence

- **WHEN** a row, or a grid with two columns as wide as what they hold, has a padded box with "Total" beside one with a
  sentence longer than the line
- **THEN** "Total" is on one line

#### Scenario: Columns as wide as their words, with no room for them all

- **WHEN** a grid of three columns as wide as what they hold has a word of 20 letters in each and is 342 wide
- **THEN** each word is whole

#### Scenario: Something meant to be wider

- **WHEN** a box with padding of 8 holds one of a fixed width of 500 in a column 342 wide
- **THEN** it is 516 wide
