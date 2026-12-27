## ADDED Requirements

### Requirement: A chart's look is a record of its package, which the theme carries

`eQuantic.UI.Charts` SHALL declare `ChartTheme`, a record that states a chart's title and subtitle, its legend,
its value axis and its category axis (each its own line, its grid, its ticks, a tick's label and a title), the
baseline, its tooltip and its marks. A chart SHALL read it from its own `style`, then from the theme's values, then
from `ChartTheme.Default`, member by member, and `Default` SHALL state every colour as a role of the theme. A
series' colour SHALL stay the theme's data palette's, and no text SHALL take it.

#### Scenario: A theme that says nothing

- **WHEN** a `BarChart` is drawn under `PhotonTheme`, which carries no `ChartTheme`
- **THEN** it is drawn as it was before the record existed, on the web and on Photon

#### Scenario: A language's axes

- **WHEN** a theme carries `new ChartTheme { ValueAxis = new() { Line = new ThemeBorderSide(0, ColorRole.Border),
  Grid = new ThemeBorderSide(1, ThemeColor.Of(ColorRole.TextPrimary, Variant.Primary).WithOpacity(0.2f)) } }`
- **THEN** the chart draws no line along its value axis and a grid in the text colour at 0.2, on both targets

#### Scenario: One chart's own style

- **WHEN** a `BarChart` is given `style: new ChartTheme { Title = new() { Role = TypeRole.TitleSmall } }`
- **THEN** that chart's title is set in that role, and another chart on the page is as the theme states

#### Scenario: A page with no chart

- **WHEN** an app's theme carries a `ChartTheme` and a page of it draws no chart
- **THEN** the page imports no module of the record

### Requirement: A line a canvas draws states its dash

`ICanvasPainter.Line` SHALL take the line's `BorderLine`, solid by default, and every realizer SHALL draw a dashed
and a dotted line with the lengths a border's side has.

#### Scenario: A dashed grid

- **WHEN** a chart's grid is `new ThemeBorderSide(1, ColorRole.Border, BorderLine.Dashed)`
- **THEN** each gridline is drawn in dashes at the same places on the web's canvas, on Photon and on the reference
  backend
