## MODIFIED Requirements

### Requirement: A constant outside the values its parameter allows is a build error

The analyzer the web SDK's generator and the native SDK's generator both carry SHALL report EQ3106, an
error, where a call hands a compile-time constant to a parameter marked
`System.ComponentModel.DataAnnotations.AllowedValuesAttribute` and the constant is none of the values
the mark lists. Numbers SHALL compare by their value, whatever type each is written in. The message
SHALL name the value, the parameter, its method, the values it takes, and the mark's `ErrorMessage`
when it has one. A value known only when the code runs, a default the parameter writes for itself and
a `params` array SHALL NOT be reported. Every factory parameter that mirrors a constructor parameter
SHALL carry the same mark and words. `Icon`'s `size` SHALL carry no mark: any size above zero is one.

#### Scenario: An icon of any size

- **WHEN** an app's code writes `Icon(Icons.Search, 18)` or `new Icon(Icons.Search, 22.5f)`
- **THEN** nothing is reported: any size above zero is an icon's

#### Scenario: An icon of a named size, written any way

- **WHEN** the size is `20`, `16`, `(float)32d`, `IconSize.Lg`, omitted, or a variable
- **THEN** nothing is reported

#### Scenario: An app's own mark

- **WHEN** an app declares `Mode([AllowedValues("grid", "list")] string mode)` and calls `Mode("table")`
- **THEN** the build fails with EQ3106: `"table" is not a value 'mode' of Mode(…) allows: it takes "grid" or "list".`

#### Scenario: An app's component, through its generated factory

- **WHEN** an app's component takes `[AllowedValues(1, Spans.Wide)] int span` and a screen calls `Tile(span: 3)`
- **THEN** the generated factory's parameter carries the mark with its values written as literals, and the
  build fails with EQ3106

#### Scenario: A mark of ints on a double

- **WHEN** a parameter `[AllowedValues(1, 2)] double zoom` is handed `2` and `3.0`
- **THEN** only `3` is reported
