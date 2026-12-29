# Spec Delta: server-actions

## ADDED Requirements

### Requirement: A mark the server registers no action for fails the build

The server registers an action for a component's public instance method alone. A `[ServerAction]` on anything else that
the browser would be given SHALL fail the build with EQ2025, once, at the mark, wherever C# takes one: a method of a type
that is no component, an interface's method whichever type takes it, a component's method that is not public, is static or
implements an interface explicitly, an operator, a conversion, a finalizer, a local function or a lambda. The message
SHALL name the type and the method and say what to write instead. A static class that crosses as functions SHALL be asked
of each method the browser is given, wherever it stands in the class. A mark in code the browser is given nothing of SHALL
say nothing: a type or a static method no page reaches, a `[ServerOnly]` type or method, and what a `[ServerOnly]` method or
an action holds. The mark is the framework's attribute, which no other SHALL derive from. Where a compiled package's interface
marks a method, the app's body that runs for a type that crosses, an heir's override included, SHALL be refused at that body,
unless it is an action itself or stays on the server, and a member the app leaves abstract SHALL say nothing. A component is
a type over the framework's `UiComponent`, whatever the app names its own classes, and one declared `file` SHALL be refused
an action, one it inherits the mark of by an override included, since the server knows it by the name C# writes for it.

#### Scenario: A class that is no component

- **WHEN** a page calls `new Store().Of()`, and `Store` is a class whose `Of` is marked `[ServerAction]`
- **THEN** the build fails with EQ2025 at the mark, naming `Store.Of()`, where the body was written into the page's code

#### Scenario: An interface's method

- **WHEN** an interface marks a method, with a body or without one, and a component or a class the page uses implements it
- **THEN** the build fails with EQ2025 at the interface's mark, once however many types take it

#### Scenario: An interface of a compiled package

- **WHEN** a package with no sources marks an interface's method, and a class or a component of the app implements it with a
  method of its own that carries no mark
- **THEN** the build fails with EQ2025 at the app's method, and builds once that method is a component's public `[ServerAction]`
  or is marked `[ServerOnly]`

#### Scenario: A base that leaves a package's method to its heirs

- **WHEN** `abstract class Shelf : StatelessComponent, IStore` declares `public abstract Task<string> Of(int n)` for the package's
  method, and `Store : Shelf` overrides it
- **THEN** the build succeeds where the override is a `[ServerAction]`, and fails with EQ2025 at the override where it carries no
  mark, whatever `Shelf` marks its own with

#### Scenario: An override in a file's own component

- **WHEN** `file class Store : Shelf` overrides a method `Shelf` marks `[ServerAction]`
- **THEN** the build fails with EQ2025 at the override, where its stub called a name the server does not have

#### Scenario: A component's method nobody can call

- **WHEN** a component marks a `private`, `protected`, `internal` or `static` method, or an explicit implementation
- **THEN** the build fails with EQ2025 at the mark, where the page held a call the server had no action for

#### Scenario: Code inside a method

- **WHEN** a local function or a lambda is marked, of a component or of any type
- **THEN** the build fails with EQ2025 at the mark, naming the method it is in and saying to move the code into an action,
  since `[ServerOnly]` keeps neither on the server

#### Scenario: One method of a static class

- **WHEN** a static class with no state declares a constant or a method before a marked one, and a page calls the marked one
- **THEN** the build fails with EQ2025 at the mark, and where the page calls the other alone it succeeds

#### Scenario: An override that answers another type

- **WHEN** a component overrides a marked `Task Of(int n)` with `override Task<string> Of(int n)`, marked or not
- **THEN** the build fails with EQ2025 at the override, naming both and the type to return, where .NET keeps the two
  apart and the server would answer the page with what the base's declares

#### Scenario: What the server registers

- **WHEN** a mark stands on a public instance method of a component, nested, internal or generic
- **THEN** the build succeeds, and the stub calls the id the server registers

#### Scenario: Code no page is given

- **WHEN** a marked method is on a type no page reaches, or on one that is `[ServerOnly]`, or the mark stands in the body of
  a `[ServerOnly]` method or of an action
- **THEN** the build says nothing

### Requirement: The build and the server read one mark

A method that overrides a marked one SHALL be a Server Action of its own type, since the attribute is inherited: its body
SHALL never cross, and its stub SHALL call the id the server registers it under, with the name and the wait its base
states where it states none. An action's `Name` SHALL be read as the constant C# reads, and written into the stub as that text, whatever it holds. What an action's body reads
SHALL NOT be written into the page for the browser.

#### Scenario: An override that says nothing

- **WHEN** a component overrides a method its base marks `[ServerAction(Name = "Kept", TimeoutSeconds = 40)]`
- **THEN** its twin invokes `<the component>/Kept` with `{ timeoutMs: 40000 }`, and nothing of its body crosses, where
  the body was written as client code

#### Scenario: A name that is a constant

- **WHEN** an action states `Name = Names.Stored`, where `const string Stored = "Kept"`
- **THEN** the stub invokes `<the component>/Kept`, where it called an action named by the expression, and an apostrophe or a
  line break in the name is the name's

#### Scenario: A service an override reads

- **WHEN** a page's override of a marked method reads a service its constructor takes, and nothing else of the page does
- **THEN** nothing of the service is written into the page
