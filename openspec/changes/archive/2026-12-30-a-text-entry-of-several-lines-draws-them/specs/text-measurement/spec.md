## ADDED Requirements

### Requirement: A measured line says which stretch of the text it holds

Every `MeasuredLine` of every `ITextMeasurer` SHALL carry the stretch of the text it holds, as two indexes in it. A line break
SHALL be on neither of the two lines it parts, a carriage return and a line feed counted as one. The spaces a wrap falls on SHALL
belong to the line they end. An empty text SHALL be one empty line, and a text that ends in a break SHALL have an empty line
after it. A line that the most lines asked for cut SHALL hold the rest of its paragraph.

#### Scenario: Two kinds of break

- **WHEN** a text holds "one", a line feed, "two", a carriage return and a line feed, and "three"
- **THEN** its three lines hold "one", "two" and "three"

#### Scenario: A text that wraps

- **WHEN** a paragraph wraps on three lines
- **THEN** each line starts where the one before it ends, and the three hold the whole paragraph
