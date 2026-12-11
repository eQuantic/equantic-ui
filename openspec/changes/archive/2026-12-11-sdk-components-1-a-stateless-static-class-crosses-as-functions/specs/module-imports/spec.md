## ADDED Requirements

### Requirement: A call to a stateless static class imports only the method it calls

A static class SHALL cross as one function per method, named `<Class>$<method>`, when it declares no
static field, no static auto-property and no static constructor. The rule SHALL reach every static
class the build writes: the SDK's, a referenced project's, and the app's own, the generated `AppUI`
included. A call to one of its methods SHALL import that function alone and return what .NET returns
for the same call. A static class that declares any of the three SHALL cross as one class, as before.

#### Scenario: A factory of the SDK's declarative surface

- **WHEN** a page's C# calls `Button("Save", onPressed: Save)` through the declarative surface
- **THEN** the page's module imports `UI$button` and no other factory, and the button it builds is
  the one .NET builds for the same call

#### Scenario: A factory of the app's own surface

- **WHEN** a page's C# calls the generated `AppUI` factory of one of the app's components
- **THEN** the page's module imports that factory's function alone, and no module of the app's bundle
  imports every component the app declares

#### Scenario: A static class of the app that qualifies

- **WHEN** an app declares `static class Prices { public static decimal Net(decimal gross) => gross / 1.23m; public static decimal Gross(decimal net) => net * 1.23m; }` and a page calls `Prices.Net(12.3m)`
- **THEN** the page's module imports `Prices$net` alone, and the call answers `10`, as .NET answers

#### Scenario: A static class with one static field stays one class

- **WHEN** an app declares `static class Counter { static int _count; public static int Next() => ++_count; }` and a page calls `Counter.Next()` twice
- **THEN** `Counter` crosses as one class, the page's module imports that class, and the calls answer
  `1` then `2`, as .NET answers
