## ADDED Requirements

### Requirement: A value of the SDK's shows all it keeps

A public struct or record of an assembly an app compiles against SHALL keep nothing that the wire's names do not fill in the
browser: each store SHALL be that of a public property held as it is, or of one whose setter takes what it answered. One that
keeps more SHALL be brought back another way, or be one no page loads, and the test that reads every such type SHALL name
it with which. A value the server loaded SHALL equal the same value made in the browser, whether it is held in a field, in a list or inside another
value, or is what a Server Action answered.

#### Scenario: A cell's text

- **WHEN** a page prefetches `SheetValue.FromText("kept")` into a field, and its first build in the browser reads its `Text`
  and compares it with `SheetValue.FromText("kept")`
- **THEN** the text is `kept` and the two are equal, as on the server

#### Scenario: A value with no text

- **WHEN** a page's field holds a `SheetValue` never set, and a list holds `SheetValue.FromNumber(5)`
- **THEN** in the browser the first equals `SheetValue.Empty` and `default`, and the second equals `SheetValue.FromNumber(5)`

#### Scenario: What an action answers

- **WHEN** a Server Action answers a list with a value of each kind
- **THEN** each equals the one the browser makes

#### Scenario: A struct that keeps something of its own

- **WHEN** a public struct of the contract computes a property from a private field, or from its own store with no setter
- **THEN** the suite fails and names the type and what it keeps
