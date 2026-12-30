# module-imports Specification

## Purpose
Which sibling modules a module the build writes imports, so that every name its text holds is defined
when the browser loads it: a type of the app or of a project it references is imported where it is
named, and a name .NET keeps for one of its own types is the app's only where the module's own code
means the app's.

## Requirements

### Requirement: A module imports every type the build writes that it names

A module the build writes SHALL import each type it names that the build writes a module for,
whatever the type is called, under the name its twin takes. A name .NET uses for one of its own types
SHALL be taken for the app's where the module's own code names a type of the app, or of a project it
references, by it, and for .NET's everywhere else.

#### Scenario: A library's class named Type

- **WHEN** a page calls `Type.Family()`, a static class a referenced project declares
- **THEN** the build writes a module `Type` and the page's module imports it

#### Scenario: The app's own class named Type

- **WHEN** a page calls `Type.Family()`, a static class the app declares
- **THEN** the build writes a module `Type` and the page's module imports it

#### Scenario: A library's exception class

- **WHEN** a page builds `new OrderException("x")`, a class a referenced project declares that
  extends `Exception`
- **THEN** the build writes a module `OrderException` and the page's module imports it

#### Scenario: A class named Math beside a file that calls System.Math

- **WHEN** the app or a referenced project declares a class `Math`, one file calls it, and another
  file calls `System.Math`
- **THEN** the first file's module imports `Math$`, and the second imports no module of the class

#### Scenario: One file that calls both

- **WHEN** a page calls `Common.Math.Twice(2) + System.Math.Max(1, 2)`, `Common.Math` being a class of
  the solution
- **THEN** the page's module imports `Math$` and writes `Math$.twice(2) + Math.max(1, 2)`

#### Scenario: An extension declared in a class named Math

- **WHEN** the app or a referenced project declares a class `Math` with an extension method `Twice`,
  and a page calls `2.Twice()`, which the build writes `Math$.twice(2)`
- **THEN** the page's module imports `Math$`, though its source names no `Math`

#### Scenario: A name with no module behind it

- **WHEN** a module names `DateTime` or `Math`, and neither the app nor a referenced project declares
  a type of that name
- **THEN** the module imports no sibling module of that name

### Requirement: A name inside a string is no reference

A module SHALL import a type only where its text names the type outside a string literal, and a resx
Designer class SHALL be no module, to the project's scan as to the parser.

#### Scenario: A page that reads a string

- **WHEN** a page reads `Strings.Title`, which the build writes `$eq.str('Strings', 'Title')`
- **THEN** the build writes no module `Strings`, and the page's module imports none

#### Scenario: A constant whose value is its class's name

- **WHEN** a page reads `Copy.Title`, a constant of the class `Copy` whose value is `"Copy"`, which the
  build inlines as `'Copy'`
- **THEN** the page's module imports no `./Copy`

### Requirement: A host with no project's compilation reads one rule

The parser and the dependency scan SHALL answer "is this class a component" by one rule. The chain of bases SHALL
decide wherever it binds, a non-private instance `Build` or `Render` where a base does not, and the base's written
name as well where there is no model. A plain class SHALL import a `[RuntimeProvided]` type through the scan where
the host has no project's compilation, as a component does.

#### Scenario: A private Build over a base that does not bind

- **WHEN** the scan reads `class Legacy : MissingBase { private int Build(int c) => c; }`, or a static `Render`, or
  a `CreateState`
- **THEN** it files a plain class, as the parser writes one

#### Scenario: A plain class over a runtime-provided helper

- **WHEN** a host with a scan and no compilation compiles `public class Probe { public int Measure() => PretendHelper.MinWidth(); }`
- **THEN** its module imports `PretendHelper` from `@equantic/runtime`

### Requirement: A module imports the name each use of a type is written with

A type the runtime exports under two names SHALL be imported under the name each use of it is written with, as the bound tree says: the build context, `ComponentContext` in C#, under `BuildContext` for an annotation and under `ComponentContext` for a construction, a static member read or called through its name, or a static method called through `using static`, and under both when a module has both.

#### Scenario: A class that annotates and constructs a context

- **WHEN** a shared class keeps a `ComponentContext?` field and returns `_context ??= new ComponentContext(theme)`
- **THEN** its module writes `new ComponentContext(theme)`, imports `BuildContext` and `ComponentContext`, and passes the runtime's `tsc`

#### Scenario: A helper that only takes a context

- **WHEN** a static helper takes a `ComponentContext` parameter and constructs none
- **THEN** its module imports `BuildContext` and not `ComponentContext`

### Requirement: Every module imports the runtime's helpers where its text names them

Every module the build writes, a component's, a class's, a static class's, a record's and a struct's, SHALL import the
runtime's `$eq` where its emitted text names it, whichever strategy wrote the name, and only there. Whether a strategy
registered the helper SHALL NOT decide the import.

#### Scenario: A static class whose one runtime call is an escape

- **WHEN** an app's static class declares `Pay(string order) => $"{Checkout}?order={Uri.EscapeDataString(order)}"`,
  and a component calls it
- **THEN** the class's module imports `$eq` from the runtime, and the call answers as .NET's does, with type
  annotations on and off; it wrote `$eq.uri.escapeData` with no import, and threw "$eq is not defined" the first time
  the method ran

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

### Requirement: A class that crosses as functions writes each module to a file of its own

The build SHALL keep a static class whole, one module of its own, when two of the modules it would write as functions
differ only in case, and SHALL refuse a runtime type compared with a class that crosses as functions with EQ2004, naming
the class.

#### Scenario: A nested type and a method that differ in case

- **WHEN** a static class declares a nested type `Net` and a method `net`
- **THEN** it is one class, and no two modules the build writes share a name on a disk that ignores case

#### Scenario: A type compared with such a class

- **WHEN** a page evaluates `x.GetType() == typeof(Prices)` and `Prices` crosses as functions
- **THEN** the build fails with EQ2004, naming `Demo.Prices`, and no module of `Prices` is imported

### Requirement: A class is evaluated after the one it extends

A page SHALL load whichever of the build's modules it names first. Where modules import each other and one of them holds the base
of a class another one holds, the build SHALL write them so that every import of any of them evaluates each class after the one
it extends, and SHALL have one definition of each class however many pages reach it. A module that stands in no such cycle SHALL
be written as if there were none. An import that only an annotation names SHALL close no cycle.

#### Scenario: A page names a base whose code makes a class derived from it

- **WHEN** a page reads `Shape.Made`, and a method of `Shape` answers `new Circle(4)`, `Circle` being a class over `Shape`
- **THEN** the page loads and reads what .NET reads

#### Scenario: A base that makes two classes derived from it

- **WHEN** a method of a base makes two classes derived from it, and a page names the base or either of them first
- **THEN** the page loads

#### Scenario: Two pages that meet the classes in different orders

- **WHEN** one page names the base, another makes the derived class, and a visit goes from either to the other
- **THEN** what one page makes is an instance of the class the other page knows

#### Scenario: Two classes that name each other

- **WHEN** two classes make each other and neither extends the other
- **THEN** each one's module is written as it was

#### Scenario: A base that names the derived class as a type

- **WHEN** a base declares a property of the derived class's type and makes none
- **THEN** a page that names the base does not download the derived class

#### Scenario: A class of a referenced project

- **WHEN** the base and the class derived from it are declared in a project the app references
- **THEN** their modules are written the same way

#### Scenario: A debugger in a class of the group

- **WHEN** a developer opens a page of a Debug build whose classes were written together
- **THEN** the page's maps lead to the C# file each class was written in

### Requirement: A module imports the type of a value it inherits

A page's module says what each value it carries is made of, and SHALL import the module of every type it says so of,
whatever holds the value: the page, or a base of it in another file, in a project the app references or in a package that
ships its sources, in a member the page can name or in a private one. A type only the code of the base names SHALL NOT be
an import of the page's.

#### Scenario: A screen of a library

- **WHEN** `Home` of the app derives from `Screen` of a library, which loads a record `Entry` of that library into a private
  field, and nothing in `Home` names `Entry`
- **THEN** the module of `Home` imports `./Entry`, and the page hydrates with the entry the server loaded

#### Scenario: The value in a list

- **WHEN** the field is a `List<Entry>` or a `Dictionary<string, Entry[]>`
- **THEN** the module of `Home` imports `./Entry`

#### Scenario: A record the library takes from another project

- **WHEN** `Entry` is declared by a project the library references, or by a package that ships its sources
- **THEN** the module of `Home` imports `./Entry`

#### Scenario: A type the base uses and the page does not carry

- **WHEN** the base's `Build` makes a `Label` of the library and holds none
- **THEN** the module of `Screen` imports `./Label`, and the module of `Home` does not
