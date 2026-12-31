## ADDED Requirements

### Requirement: Every measurer charges a space its advance

Every measurer a shell registers SHALL charge a space its advance wherever it stands in a paragraph, a text that is only a
space and the end of a paragraph included, and the raster it draws SHALL be as wide as what it measured. The spaces a wrap
falls on SHALL take no room, and those a paragraph ends with SHALL take no more than the room its line leaves them.

#### Scenario: A lone space

- **WHEN** each measurer the machine hosts measures " ", "n n" and "nn" with no bound
- **THEN** the first is as wide as the difference of the other two

#### Scenario: A paragraph that ends in a space

- **WHEN** "n ", and "n " before a line break, are measured with no bound, in as many lines as they take and in one
- **THEN** each line that holds "n " is one space wider than "n"

#### Scenario: A text with runs and its plain twin

- **WHEN** "one house, two men and a son" is laid out as three runs and as one text
- **THEN** both are as wide

#### Scenario: What a caret stands after

- **WHEN** "n" and "n " are drawn
- **THEN** the second is wider by the space
