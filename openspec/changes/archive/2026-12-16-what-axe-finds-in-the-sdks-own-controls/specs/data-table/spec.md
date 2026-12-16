## ADDED Requirements

### Requirement: The selection column's checkboxes are named for what they select

A table that selects rows SHALL name each checkbox of its selection column for what it does, in the culture's own words,
since no words are drawn beside them: the header's selects every row ("Select all rows"), and a row's selects that row by
its place among the rows ("Select row 2"). A `Checkbox` SHALL take a `Label`, its accessible name when no words are
drawn beside it, as a `Switch` does.

#### Scenario: A table of two rows that selects

- **WHEN** a table of two rows with a selection is drawn, in English
- **THEN** its checkboxes read "Select all rows", "Select row 1" and "Select row 2", on the web and on Photon

#### Scenario: The culture's words

- **WHEN** the same table is drawn in pt-BR
- **THEN** its checkboxes read "Selecionar todas as linhas", "Selecionar a linha 1" and "Selecionar a linha 2"
