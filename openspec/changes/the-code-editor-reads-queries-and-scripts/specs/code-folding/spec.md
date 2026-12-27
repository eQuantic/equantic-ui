## ADDED Requirements

### Requirement: The folds of a file of settings

TOML and INI SHALL fold a section, from the line that names it to the last one that says something before the next section. TOML SHALL
fold what is indented too, and a line SHALL start one region alone. YAML SHALL fold by indentation, where the item of a list is deeper
than a key at its own column.

#### Scenario: A section with a comment after it

- **WHEN** a file of INI reads `[a]`, `b = 1`, an empty line and `[c]`
- **THEN** one region goes from line 0 to line 1, counted from 0

#### Scenario: A list right under its key

- **WHEN** a file of YAML reads `on:`, `- push`, `- pull` and `jobs:`, all at the edge of their lines
- **THEN** one region goes from line 0 to line 2, and none starts on `- push`
