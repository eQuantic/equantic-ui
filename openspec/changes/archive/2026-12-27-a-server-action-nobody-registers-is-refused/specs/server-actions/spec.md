# Spec Delta: server-actions

## ADDED Requirements

### Requirement: A mark the server registers no action for fails the build

The server registers an action for a component's public instance method alone. A `[ServerAction]` on anything else that
the browser would be given SHALL fail the build with EQ2025, once, at the mark, wherever C# takes one: a method of a type
that is no component, an interface's method whichever type takes it, a component's method that is not public, is static or
implements an interface explicitly, an operator, a conversion, a finalizer, a local function or a lambda. The message
SHALL name the type and the method and say what to write instead. A mark in code the browser is given nothing of SHALL
say nothing.

#### Scenario: A class that is no component

- **WHEN** a page calls `new Store().Of()`, and `Store` is a class whose `Of` is marked `[ServerAction]`
- **THEN** the build fails with EQ2025 at the mark, naming `Store.Of()`, where the body was written into the page's code

#### Scenario: An interface's method

- **WHEN** an interface marks a method, with a body or without one, and a component or a class the page uses implements it
- **THEN** the build fails with EQ2025 at the interface's mark, once however many types take it

#### Scenario: A component's method nobody can call

- **WHEN** a component marks a `private`, `protected`, `internal` or `static` method, or an explicit implementation
- **THEN** the build fails with EQ2025 at the mark, where the page held a call the server had no action for

#### Scenario: Code inside a method

- **WHEN** a local function or a lambda of a component is marked
- **THEN** the build fails with EQ2025 at the mark, naming the method it is in

#### Scenario: What the server registers

- **WHEN** a mark stands on a public instance method of a component, nested, internal or generic
- **THEN** the build succeeds, and the stub calls the id the server registers

#### Scenario: Code no page is given

- **WHEN** a marked method is on a type no page reaches, or on one that is `[ServerOnly]`
- **THEN** the build says nothing

### Requirement: The build and the server read one mark

A method that overrides a marked one SHALL be a Server Action of its own type, since the attribute is inherited: its body
SHALL never cross, and its stub SHALL call the id the server registers it under, with the name and the wait its base
states where it states none. An action's `Name` SHALL be read as the constant C# reads. What an action's body reads
SHALL NOT be written into the page for the browser.

#### Scenario: An override that says nothing

- **WHEN** a component overrides a method its base marks `[ServerAction(Name = "Kept", TimeoutSeconds = 40)]`
- **THEN** its twin invokes `<the component>/Kept` with `{ timeoutMs: 40000 }`, and nothing of its body crosses, where
  the body was written as client code

#### Scenario: A name that is a constant

- **WHEN** an action states `Name = Names.Stored`, where `const string Stored = "Kept"`
- **THEN** the stub invokes `<the component>/Kept`, where it called an action named by the expression

#### Scenario: A service an override reads

- **WHEN** a page's override of a marked method reads a service its constructor takes, and nothing else of the page does
- **THEN** nothing of the service is written into the page
