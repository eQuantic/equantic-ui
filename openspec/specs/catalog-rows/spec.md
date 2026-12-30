# catalog-rows Specification

## Purpose
Where the rows of a `ListItem` and of a `Table` draw what they hold, the same on the web and on Photon.

## Requirements

### Requirement: A row of a list or of a table draws in its middle

A `ListItem` and a row of a `Table` SHALL draw what they hold with as much room over it as under it, on both targets, whether the
row is as tall as its least height or as what it holds. The row's height SHALL be the greater of the two. A `Table` SHALL reach
it with no node of a cell's own.

#### Scenario: A list's row of one line

- **WHEN** a `ListItem` with a title alone is drawn in the default theme
- **THEN** its row is 52 tall, with 16 over the title's line of 20 and 16 under it

#### Scenario: A list's row of two lines

- **WHEN** a `ListItem` with a title and a subtitle is drawn
- **THEN** its row is 68 tall, and what is over the title equals what is under the subtitle

#### Scenario: A table's row of words

- **WHEN** a `Table`'s row holds one line of text in each cell
- **THEN** its row is 44 tall, with 12 over the words' line of 20 and 12 under it
