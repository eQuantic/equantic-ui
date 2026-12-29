## ADDED Requirements

### Requirement: A Server Action a call cannot name fails the build

A call names an action by its component and its name alone. A `[ServerAction]` that is generic, one of a generic component no heir
can override, and a second one under a name the component has, by `new` or by a stated `Name`, SHALL fail the build with EQ2025
where it is declared, saying what to write instead. A component that derives from a generic one and leaves its action as it is SHALL
fail it at its name, the first of a line alone, and code that makes the generic one SHALL fail it where it does, as SHALL code of the
browser's that calls the generic one's by `base`. An action a component inherits SHALL count, and overloads of one name SHALL
stay EQ1007's. The server SHALL register nothing for a generic component, and SHALL stop at start over a generic action, naming it.

#### Scenario: A generic action

- **WHEN** a component declares `[ServerAction] public Task<T> Read<T>(string key)`
- **THEN** the build fails with EQ2025 at the mark, and says to write one for each type the page asks for

#### Scenario: A generic component

- **WHEN** `class Shelf<T> : StatelessComponent` declares an action that is not `virtual`
- **THEN** the build fails with EQ2025 at the mark, and a `virtual` one builds, for the component that overrides it

#### Scenario: A generic component's action nobody overrides

- **WHEN** `class Books : Shelf<string>` overrides no action of `Shelf<T>`, or a page writes `new Shelf<int>()`
- **THEN** the build fails with EQ2025 at `Books`, saying to override it there, or at the `new`, saying to make a component that does

#### Scenario: A generic component's action called by `base`

- **WHEN** `Books` overrides `Of`, and its `Click` awaits `base.Of()`
- **THEN** the build fails with EQ2025 at the call, saying to make it in an action, where the server runs `base.Of()` as C# does

#### Scenario: One that hides its base's

- **WHEN** a component declares `[ServerAction] public new Task<int> Of()` over a base's action `Of`
- **THEN** the build fails with EQ2025 at the heir's, where the server stopped at start

#### Scenario: One that hides its base's under a name of its own

- **WHEN** the heir's states `Name = "Mine"`, or the base's is no action
- **THEN** it builds, and a call of each runs the one C# calls

#### Scenario: Two under one name

- **WHEN** two methods of a component state `Name = "Save"`, or one states the name another has
- **THEN** the build fails with EQ2025 at the second

### Requirement: The answer of a Server Action with no Task is waited for, or the build refuses its reading

The browser has an action's answer later. Where code reads the answer of a `[ServerAction]` that returns neither a `Task` nor a
`ValueTask`, the call SHALL be awaited where C#'s own code is async, and so SHALL one nobody reads there, since what C# writes after
it runs after the action. Anywhere else a call whose answer is read, and such an action
handed on as a delegate that answers, SHALL fail the build with EQ2026 at the call, and a call nobody reads SHALL build. A cast
that something is written for, such as an enum's to a number, reads the answer. The filter of a `catch` waits for nothing, so a call read there SHALL fail it in async code too. Neither does `SetState`: a call read in a
lambda handed to it SHALL fail the build, async or not, and an async method or local function handed to it that reads one SHALL at its
name there. A call nobody reads in such a lambda SHALL NOT be awaited, since the screen is drawn with the state set after it. An action like it that implements an interface's method, or overrides a method that is no action, SHALL fail the build with EQ2026
at the action, since a call through that method names no action, unless the method is `[ServerOnly]`. One that answers nothing SHALL be neither.
A function the compiler writes around C# code to run it in place SHALL be async, and awaited, where that code awaits, and a `Task` that
code answers SHALL be handed on as it is, waited for only where C# awaits it.

#### Scenario: Read in an async method

- **WHEN** an async method computes `Greeting("Ana") + "!"`, and `Greeting` is a `[ServerAction]` that returns `string`
- **THEN** it answers what .NET answers, where it was the text of a promise

#### Scenario: An answer in an arm

- **WHEN** an async method answers `Count() switch { 3 when IsOpen() => Greeting("Ana"), _ => await Later() }`
- **THEN** each part is awaited where C# runs it, and an arm C# does not reach calls nothing. The module held an `await` in a
  function that was not async, and did not load

#### Scenario: A `Task` an arm answers

- **WHEN** an async method keeps `await Kind() switch { 1 => Load(), _ => Reload() }` in a `Task<string>`, and awaits it later
- **THEN** what stands between the two runs before the task ends, and an exception of the task leaves at its `await`

#### Scenario: Read where nothing can wait

- **WHEN** a getter, a field, `Build`, or a lambda or a local function that is not async reads the answer
- **THEN** the build fails with EQ2026 at the call, and says to read it in async code or to answer a `Task`

#### Scenario: Read in a filter, or while the state is set

- **WHEN** an async method reads the answer in `catch (Exception) when (IsOpen())`, or in `SetState(async () => _said = Greeting("Ana"))`
- **THEN** the build fails with EQ2026 at the call, and says to read it before the `try`, or before `SetState`

#### Scenario: An async method handed to `SetState`

- **WHEN** a page writes `SetState(Fill)`, and `Fill` is an `async void` method that reads the answer
- **THEN** the build fails with EQ2026 at `Fill` in that call, and `Fill()` called anywhere else builds

#### Scenario: An answer a `Task` takes

- **WHEN** code that is not async writes `Task.FromResult(Greeting("Ana"))`, or `Task.Run(() => Greeting("Ana"))`
- **THEN** it builds, and who awaits the `Task` reads the answer

#### Scenario: An answer converted on its way to a `Task`

- **WHEN** that code writes `Task.FromResult((int)Kind())` over an enum, or `Task.FromResult<long?>(Count())`
- **THEN** the build fails with EQ2026 at the call, and `Task.FromResult<object>(Greeting("Ana"))`, which writes nothing, builds

#### Scenario: Handed on as a delegate

- **WHEN** a page passes such an action as a `Func<string>`
- **THEN** the build fails with EQ2026 at the action's name, and one that answers nothing builds as an `Action`

#### Scenario: Through a contract

- **WHEN** such an action implements an interface's `string Of()`, or overrides `ToString()`
- **THEN** the build fails with EQ2026 at the action, once however many types inherit it or take the interface

## MODIFIED Requirements

### Requirement: A Server Action states how long the browser waits for it

An action marked `[ServerAction(TimeoutSeconds = n)]` SHALL be invoked by its stub with `timeoutMs` set to
`n` seconds, and the browser SHALL abandon the call, throwing, only once that time has passed. An action that
states no timeout, or 0, SHALL keep the runtime's 30 seconds and its stub SHALL be written as before. The value
SHALL be read as a constant of any type C# converts to `int`, one a base of another project states included, and a value below 0 or above 600, or one the build cannot read as a constant,
SHALL be refused at build time with EQ2017, at the argument's line.

#### Scenario: An action that states two minutes

- **WHEN** a page declares `[ServerAction(TimeoutSeconds = 120)] Task<string> Run()`
- **THEN** its stub calls `invoke('<id>', [], { timeoutMs: 120000 })`, and a call still unanswered at 30 seconds goes on waiting until 120

#### Scenario: An action that states none

- **WHEN** a page declares `[ServerAction] Task<string> Load()`
- **THEN** its stub calls `invoke('<id>', [])`, and the call is abandoned at 30 seconds

#### Scenario: A constant expression

- **WHEN** an action states `TimeoutSeconds = TwoMinutes`, where `const int TwoMinutes = 2 * 60`
- **THEN** its stub hands `{ timeoutMs: 120000 }`

#### Scenario: A value the stub could not honour

- **WHEN** an action states `TimeoutSeconds = -5`, `601` or `60 * 60`
- **THEN** the build fails with EQ2017 at the line of that argument, naming the component, the action and the value

#### Scenario: A constant of a narrower type

- **WHEN** an action states `TimeoutSeconds = Wait`, where `const short Wait = 120`
- **THEN** its stub hands `{ timeoutMs: 120000 }`, where the call was abandoned at 30 seconds

### Requirement: A Server Action gives nothing back by reference

An answer carries the action's result alone, so a Server Action with a `ref` or an `out` parameter SHALL fail the build with EQ2022, at
the parameter, naming the component, the action and the parameter, and saying to answer a value that holds both. One error SHALL be
reported for each such parameter. An action that answers by reference (`ref` or `ref readonly`) SHALL fail the same way, at its return
type. A component declared inside another SHALL be charged with its own actions, and the outer one with none of them. An `in` or a `ref readonly` parameter, which the action only reads, SHALL build and SHALL be sent as
its value, a `CancellationToken` being the request's as it is by value. A `[ServerOnly]` method SHALL keep every shape C# has.

#### Scenario: An out parameter

- **WHEN** a component declares `[ServerAction] public Task<bool> TryFind(string word, out string label)`
- **THEN** the build fails with EQ2022 at `out string label`

#### Scenario: A token by reference

- **WHEN** an action declares `ref CancellationToken stop`
- **THEN** the build fails with EQ2022 at that parameter, where the stub kept the token in the browser and the server refused the call

#### Scenario: A result by reference

- **WHEN** an action declares `public ref int Count()`
- **THEN** the build fails with EQ2022 at `ref int`

#### Scenario: An action of a component inside another

- **WHEN** a component declares a nested component whose action takes `out string label`
- **THEN** the error names the nested component, and the outer one builds with its own actions

#### Scenario: A parameter that is only read

- **WHEN** an action declares `in int count`, or `ref readonly int count`
- **THEN** it builds, and its stub sends the count

#### Scenario: A method that stays on the server

- **WHEN** a `[ServerOnly]` method of the component declares `out string label`
- **THEN** it builds, and nothing of it crosses

#### Scenario: An argument passed with in, through an interface

- **WHEN** a page calls an action that takes `in int count` through an interface the component implements
- **THEN** the server receives the count, where the browser sent the object it hands an `in` argument in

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

- **WHEN** a mark stands on a public instance method of a component, nested or internal, or on a `virtual` one of a generic component
- **THEN** the build succeeds, and the stub calls the id the server registers

#### Scenario: Code no page is given

- **WHEN** a marked method is on a type no page reaches, or on one that is `[ServerOnly]`, or the mark stands in the body of
  a `[ServerOnly]` method or of an action
- **THEN** the build says nothing
