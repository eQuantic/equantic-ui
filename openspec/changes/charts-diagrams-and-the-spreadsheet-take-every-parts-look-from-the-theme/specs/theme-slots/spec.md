## ADDED Requirements

### Requirement: A diagram's parts are a slot of the theme

`IAppTheme.Diagram` SHALL answer a `DiagramTheme`, null by default, which `Mermaid` reads after its own `style`
and before `DiagramTheme.Default`. It SHALL state a node, a decision, a line, an arrowhead and a label at rest and
a set laid over them for a sequence diagram, the distances of each layout, and the code slot laid over where the
source is shown as code. `Mermaid` SHALL write no look, and a rendered document SHALL lay its own diagram look
over the theme's for a fence.

#### Scenario: A brand's nodes

- **WHEN** a theme states `Diagram = new() { Rest = new() { Node = new() { Background = tone, Shape =
  ShapeScale.Medium }, Line = new ThemeBorderSide(1, ink) } }`
- **THEN** a flowchart's boxes stand on `tone` with that corner, its edges and arrowheads are 1 wide in `ink`, a
  rounded node keeps its round ends, and the layout places every box where it did

#### Scenario: A distance that is no whole number

- **WHEN** a theme states `NodeHeight = 36.5f`
- **THEN** building a diagram fails naming `DiagramTheme.NodeHeight`, on the server, in the browser and on Photon

#### Scenario: A source that is no diagram

- **WHEN** a `Mermaid` is given a source of a grammar it does not draw
- **THEN** the source is shown as code, drawn by the theme's code slot with `Fallback` laid over it

### Requirement: The spreadsheet's slot states its parts

`SheetTheme` SHALL state a header and a cell at rest (`Rest`), the sets laid over a header the selection crosses
and one whose whole column or row is selected, the gridline, a range, the active cell, the fill handle and its
preview, a pointed range, the editor and the look laid over it while its entry is refused, the three bars, and a
whole slot laid over while the grid does not hold the keyboard. `SheetTheme` SHALL hold no loose colour, and
`Spreadsheet`, `FormulaBar`, `NameBox` and `StatusBar` SHALL write no look. The sizes the grid's geometry reads
SHALL be resolved from the slot once per build.

#### Scenario: A header's type and a cell's padding

- **WHEN** a theme states `Sheet = new() { Rest = new() { Header = new() { Role = TypeRole.LabelSmall },
  Cell = new() { Padding = EdgeInsets.Symmetric(8, 4) } } }`
- **THEN** the column letters and the row numbers are set in that role, a cell's text starts 8 from its gridline,
  and the caret of a cell being edited stands on its text, on both targets

#### Scenario: A grid without the keyboard

- **WHEN** a theme states `Unfocused = new() { Range = new() { Background = faint } }` and the keyboard leaves the
  grid
- **THEN** the selected range is on `faint`, and on the theme's range fill again when the keyboard returns

#### Scenario: Photon's sheet is unchanged

- **WHEN** the goldens of the spreadsheet are run under `PhotonTheme`
- **THEN** none moves
