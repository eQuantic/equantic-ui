## MODIFIED Requirements

### Requirement: A package of write-once C# reaches the browser as a referenced project does

A package that packs its sources with an `EqSourceLibrary.marker` at their root SHALL be compiled by an app's build
from those sources, by every rule a project the app references is compiled by: only what the browser code reaches,
in the package's own C# scope and with the compile items, the constants and the nullable context its own compiler
used, which the marker holds. A marker that does not say one of them SHALL stop the build. A type SHALL be provided by the runtime only when its assembly is one the runtime carries, whatever its
namespace. Beside the source tree, a `ProjectReference` to a project whose directory holds the marker SHALL be
compiled the same way, although the project is one of the SDK's.

#### Scenario: A namespace that starts like the engine's

- **WHEN** a page reaches `FormulaCalculator`, declared in the namespace `eQuantic.UI.Sheet.Formulas` by the
  package's assembly
- **THEN** the bundle holds a module `FormulaCalculator` that the page's module imports, and nothing imports it from
  `@equantic/runtime`

#### Scenario: A package written by someone else

- **WHEN** an app references a package, not this repository's, that packs a static class `Tax` with the marker, and a
  page calls `Tax.Of(100)`
- **THEN** the bundle holds a module `Tax` and the page computes in the browser what it computes on the server

#### Scenario: The consumer's path

- **WHEN** the formula package is packed to a local feed and an app restores it from there, as an app restores it
  from nuget.org
- **THEN** the app builds, its bundle holds the engine's modules, and `=1+1` shows `2` in the browser
