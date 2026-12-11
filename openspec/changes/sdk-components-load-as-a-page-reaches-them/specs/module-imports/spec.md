## ADDED Requirements

### Requirement: A module imports a library type from the module that exports it

A module the build writes SHALL import a type the runtime provides from the module that exports it,
as the runtime's manifest says: from `@equantic/runtime` when the core exports it, and from
`@equantic/runtime/<Entry>` when a module of the runtime's set exports it. A type the runtime
provides that the manifest does not hold SHALL fail the build with an `EQ` error naming the type.

#### Scenario: A component of the library

- **WHEN** a page's C# builds a `CodeEditor` with `new CodeEditor(…)`
- **THEN** the page's module imports `CodeEditor` from `@equantic/runtime/CodeEditor`

#### Scenario: A type of an engine

- **WHEN** a page's C# names `CodeRange`
- **THEN** the page's module imports it from `@equantic/runtime/eQuantic.UI.Code`

#### Scenario: A type of the core

- **WHEN** a page's C# builds a `Column`
- **THEN** the page's module imports `Column` from `@equantic/runtime`

#### Scenario: A type the manifest does not hold

- **WHEN** a page names a runtime-provided type the runtime's manifest does not list
- **THEN** the build fails with an `EQ` error naming the type, and no module is written for the page

### Requirement: A call to a stateless static class imports only the method it calls

A static class with no static field (a constant excepted), no stored static property and no static
constructor SHALL cross as one function per method, named `<Class>$<method>`. A call to one of its
methods SHALL import that function alone and return what .NET returns for the same call.

#### Scenario: A factory call

- **WHEN** a page's C# calls `Button("Save", onPressed: Save)` through the declarative surface
- **THEN** the page's module imports `UI$button` and no other factory, and the button it builds is
  the one .NET builds for the same call

#### Scenario: A static class that holds state stays one class

- **WHEN** a static class declares a static field that is not a constant
- **THEN** its twin is one class, as before, and a call to its method imports that class
