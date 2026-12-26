## ADDED Requirements

### Requirement: A container is no wider than its room for a word

On every target a container that takes the width of what it holds SHALL be no wider than the room it stands in when what is
wider is a word, and the word SHALL be broken inside it. The room is a column's, a stack's, a share of a row whose own width is
given to it, a width in pixels or of the window, and for a `Positioned` the whole of its stack. A word that fits its line SHALL be
whole where a width is asked of the words: in a row, in a grid's column as wide as what it holds, in a line inside another, in the
parts of a row that is as wide as what it holds, and on the web in a `Positioned` with little of its stack left past its edge. A
container of something meant to be wider than the room, a box of a fixed width or what a scroll view scrolls to, SHALL be as wide
as it, and SHALL stand where it stood.

#### Scenario: A container in a column that starts its children

- **WHEN** "Datenschutzerklärungsformularübersicht", in the display role, stands in a `Column`, a `Box` with padding and no
  width, a `Pressable`, or a `Stack`, centred or not, in a column 342 wide that starts its children
- **THEN** the container is no wider than 342 and the word is drawn over more than one line inside it

#### Scenario: Before the page's script runs

- **WHEN** a page with such a box is drawn from the server's HTML with no script, and again once it hydrated
- **THEN** the box stops at its column alike

#### Scenario: A share of a row

- **WHEN** a row 342 wide holds a block of 40 and a box, a `Pressable`, a `Stack` or a row that wraps with that word, in a
  `Flexible`, or a box with it in one 280 wide, and when such a row fills a box, or a column that starts its children by its own
  alignment, or stands in a box as wide as the window less an inset
- **THEN** the word is broken inside that share

#### Scenario: Equal parts of a row as wide as what it holds

- **WHEN** a row with "OK" and "Settings" in a `Flexible` each stands in a column that starts its children, beside a text in
  another row, in a `Pressable`, in a corner of a stack, in an open panel or in a view that scrolls sideways
- **THEN** each word is on one line

#### Scenario: An open panel beside a sentence

- **WHEN** a control in a row, with a sentence beside it, opens a panel that holds that word
- **THEN** the panel is no wider than a panel may be, and the word is broken inside it

#### Scenario: A short word beside a long sentence

- **WHEN** a row, or a grid with two columns as wide as what they hold, has a padded box with "Total" beside one with a
  sentence longer than the line
- **THEN** "Total" is on one line

#### Scenario: Columns as wide as their words, with no room for them all

- **WHEN** a grid of three columns as wide as what they hold has a word of 20 letters in each and is 342 wide
- **THEN** each word is whole

#### Scenario: A line inside a line

- **WHEN** a row has a sentence longer than itself beside another row, a column or a row that wraps, and "Total" stands in it, in a
  `Flexible` too
- **THEN** "Total" is on one line

#### Scenario: A label on an icon

- **WHEN** a `Stack` as wide as the icon of 24 it holds has a `Positioned` with "Beta", or a stack 342 wide has one 300 from its
  start with "December"
- **THEN** on the web the word is on one line, and runs past the stack

#### Scenario: Something meant to be wider

- **WHEN** a box with padding of 8 holds one of a fixed width of 500 in a column 342 wide
- **THEN** it is 516 wide

#### Scenario: A box wider than its part of a line

- **WHEN** a row holds a stack 100 wide at most with a block of 200 in it, centred, after a block of 16 and a gap of 8
- **THEN** the block starts at 24, where the part does

#### Scenario: A text in markup of the app's own

- **WHEN** a text stands in an element an app writes with `HtmlElement` in a line of its own style
- **THEN** it is drawn as its words ask, as with no rule of this requirement
