## ADDED Requirements

### Requirement: The census moves a package's record as it moves a slot

The census SHALL treat every record of the catalog's assemblies that implements `IMergedValue` and states a
`Default` of its own type as a slot the theme carries in its values: the probe theme SHALL carry its `Default`,
every member of it, a nested record's of the same assembly included, SHALL be moved to another value, and a
member that moves nothing SHALL be listed as a slot's is.

#### Scenario: A chart's record

- **WHEN** the census is run
- **THEN** `ChartTheme` is among the records it moves, and a `BarChart`'s title, legend and labels differ under
  the moved theme

#### Scenario: A member nothing reads

- **WHEN** a member is added to `ChartAxisTheme` and no chart reads it
- **THEN** the census fails naming `ChartTheme.ValueAxis` and the member, as moving nothing

### Requirement: The census reads what a canvas draws

The census SHALL run a canvas's drawing against a painter that records, and SHALL read each fill's colour and
corner and each line's colour, width and dash as looks. Where a shape stands and how large it is SHALL be layout
and no look.

#### Scenario: A gridline written in the component

- **WHEN** `BarChart` draws its gridlines in `theme.Border` again
- **THEN** the census fails naming `BarChart`, the line's colour and `Border`

### Requirement: The chart, the diagram and the spreadsheet write no look of their own

`BarChart`, `Mermaid`, `Spreadsheet`, `FormulaBar`, `NameBox` and `StatusBar` SHALL read no colour of the theme
but the data palette's, no variant's colours, no type role, no spacing step and no shape step in their builds: each
part's look is its record's or its slot's. The census SHALL draw a flowchart and a sequence diagram, and a sheet
with a selection, an editor and a pointed range, focused and not. When this holds, every file of the census SHALL
hold only `kept:` lines and lines that carry the issue that owns them.

#### Scenario: A diagram the census did not draw

- **WHEN** the census is run
- **THEN** it builds a `Mermaid` that draws a diagram, and no member of `DiagramTheme` is listed as moving nothing
