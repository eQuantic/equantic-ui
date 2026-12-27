## ADDED Requirements

### Requirement: Pickers, the calendar and the file upload write no look of their own

`Select`, `TimePicker`, `DatePicker`, `DateTimePicker`, `Calendar` and `FileUpload` SHALL read no colour of the
theme, no variant's colours, no type role, no spacing step and no shape step in their `Build`: each part's look is
its slot's. The census SHALL draw each picker open, a calendar with today, a chosen day and a day out of range, and
an upload under a carried file and with a failed row, so that every member of `InputTheme.Options`,
`InputTheme.Upload` and `CalendarTheme` moves a cell; its lines for the six SHALL be `kept:` ones.

#### Scenario: A look put back in a component

- **WHEN** `Calendar.Cell` fills a chosen day with `theme.Colors(Variant.Primary).Base` again
- **THEN** the source test fails naming what the file reads, and the census fails naming the look

#### Scenario: A panel the census did not draw

- **WHEN** the census is run with an open `DatePicker`
- **THEN** `CalendarTheme.Panel` and `.Opener` each move a tree, and no member of `CalendarTheme` is listed as
  moving nothing
