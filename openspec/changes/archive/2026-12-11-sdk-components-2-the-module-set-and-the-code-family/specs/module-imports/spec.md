## ADDED Requirements

### Requirement: A module imports a library type from the module that exports it

A module the build writes SHALL import a type the runtime provides from the module that exports it,
as the runtime's manifest says: from `@equantic/runtime` when the core exports it, and from
`@equantic/runtime/<Entry>.js` when a module of the runtime's set exports it. A type the runtime
provides that the manifest does not hold SHALL fail the build with an `EQ` error naming the type.

#### Scenario: A component of the library

- **WHEN** a page's C# builds a `CodeEditor` with `new CodeEditor(…)`
- **THEN** the page's module imports `CodeEditor` from `@equantic/runtime/CodeEditor.js`

#### Scenario: A type of an engine

- **WHEN** a page's C# names `CodeRange`
- **THEN** the page's module imports it from `@equantic/runtime/eQuantic.UI.Code.js`

#### Scenario: A type of the core

- **WHEN** a page's C# builds a `Column`
- **THEN** the page's module imports `Column` from `@equantic/runtime`

#### Scenario: A type the manifest does not hold

- **WHEN** a page names a runtime-provided type the runtime's manifest does not list
- **THEN** the build fails with an `EQ` error naming the type, and no module is written for the page
