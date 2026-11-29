## ADDED Requirements

### Requirement: A module imports every type a construction builds, however the construction spells it

A module SHALL import each type its code builds, from the runtime for a type the runtime provides and from its sibling
module for one the build writes, whether the construction is an explicit `new T(...)`, a target-typed `new(...)`, or an
element of a collection expression. A construction that writes the type's name SHALL register it for the module's
import, since a target-typed `new(...)` holds no type in its syntax for an import scan to read.

#### Scenario: A vocabulary record built as an argument

- **WHEN** a page's tree builds the app's record with a target-typed `new(0.7f, 0.35f)` as its `Point` argument
- **THEN** the page's module writes `new Point(...)` and imports `Point` from `@equantic/runtime`

#### Scenario: A vocabulary record built in a collection expression

- **WHEN** a page's tree sets `Spans = [new("a"), new("b", Mono: true)]` on a `Text`
- **THEN** the page's module writes `new TextRun(...)` and imports `TextRun` from `@equantic/runtime`

#### Scenario: The app's own record built so

- **WHEN** a page builds the app's own record with a target-typed `new(...)`, inside and outside a collection expression
- **THEN** the page's module imports it from its sibling module
