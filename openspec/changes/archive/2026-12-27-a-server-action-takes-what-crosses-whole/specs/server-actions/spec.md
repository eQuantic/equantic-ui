## ADDED Requirements

### Requirement: A Server Action takes what crosses whole, and the build says what does not

A Server Action SHALL take a parameter of the app's own class, record, struct or enum, of each type of .NET's own that crosses whole from the
browser to the server and back, and of an array, a collection, a tuple or a pair of them. The types of .NET's own SHALL be one list, which the
endpoint reads before it reads an argument and the build reads where the action is declared. A parameter the server would refuse for its
type SHALL fail the build with EQ2023, at the parameter, naming the type it holds where that is what is refused. Whose a type is SHALL be
its assembly's to say and never its namespace's, in the build as on the server: the app's own types are taken whatever their namespace. A type
of .NET's base library SHALL be taken by the list alone, whatever the app opted in, and one the list does not hold SHALL fail the build,
whichever reference assembly the app compiles against names it. A type of a package, or of any other assembly of .NET's
(`System.Collections.Immutable`, `System.ObjectModel`, `System.Text.Json`), SHALL build, and be refused by the server unless the app opted its
assembly in. A generic collection, whoever declares it, SHALL be taken only where each type it is made of is, and a dictionary of .NET's that the
wire writes and never reads, an `ImmutableDictionary` or a `ConcurrentDictionary`, SHALL be refused by both, its assembly opted in or not. An
interface of the app's, a pointer, a `ref struct` and an abstract class with no converter of its own SHALL fail the build: `[JsonDerivedType]`
reads one by a discriminator, and a page writes none. What the members of a class of the app's are is not asked. A `byte[]` is the one type of the list a page's own value of which is still refused
(#2848). An argument that is no value of its type, a number out of its range among them, SHALL be refused as a payload that cannot be read.

#### Scenario: A date, a set and a queue

- **WHEN** a page calls `Taken(DateOnly day, HashSet<DateOnly> off, Queue<long> waiting)`
- **THEN** the action is handed the values the page built, and what it answers of them is what C# declares

#### Scenario: A type the server refuses

- **WHEN** a component declares `[ServerAction] Task Note(StringBuilder text)`
- **THEN** the build fails with EQ2023 at `StringBuilder text`

#### Scenario: A type held by another

- **WHEN** a component declares `[ServerAction] Task Ask((string Word, Range Part) asked)`
- **THEN** the build fails with EQ2023 at that parameter, and the message names `Range`

#### Scenario: An upload inside another value

- **WHEN** a component declares `[ServerAction] Task Keep(List<UploadedFile> scans)`
- **THEN** the build fails with EQ2023, and says to take the file as a parameter of its own

#### Scenario: A type of a package

- **WHEN** an action takes a type of a package and the app calls `AllowServerActionTypesFrom` with its assembly
- **THEN** it builds and is called, and without that call the server refuses it

#### Scenario: A type of the base library an app opted in

- **WHEN** an app calls `AllowServerActionTypesFrom(typeof(object).Assembly)` and a request reaches an action that takes a `StringBuilder`
- **THEN** the server refuses the argument, as with no assembly opted in

#### Scenario: A type of the base library the reference assemblies name elsewhere

- **WHEN** an action takes a `Vector2`, which an app compiles from `System.Numerics.Vectors`, or an `ImmutableList<int>`
- **THEN** the first fails the build with EQ2023, and the second builds and is taken once the app opts its assembly in

#### Scenario: An abstract class

- **WHEN** an action takes an abstract class of the app's, with `[JsonDerivedType]` or without
- **THEN** the build fails with EQ2023, and one with a `[JsonConverter]`, or an attribute the app derives from it, builds

#### Scenario: A collection of an assembly the app opted in

- **WHEN** an app opts in the assembly of `ImmutableList<T>`, and actions take an `ImmutableList<int>` and an `ImmutableList<object>`
- **THEN** the first builds and is called, and the second fails the build with EQ2023 and is refused by the server, naming `object`

#### Scenario: An app's type in a namespace of .NET's

- **WHEN** an app declares `record Basket(string Name)` in `Microsoft.Contoso.Shop` and an action takes one
- **THEN** it builds and is called

#### Scenario: A number out of range

- **WHEN** a request sends `["99999999999999999999"]` for a `long`
- **THEN** it is answered 400, where it was answered as the action's failure, and so is a `SortedList` whose keys have no order

#### Scenario: A later .NET

- **WHEN** a version of .NET brings a type System.Text.Json reads as one value or as a collection
- **THEN** the suite fails until the type is on the list, with a case that shows it crosses, or is listed with the reason it is not

### Requirement: A stack keeps its top across the wire

A `Stack<T>` an action takes or answers, alone, in another collection or as a member of an app's type, SHALL have on the server the order the page
gave it, and in the page the order the server gave it. System.Text.Json writes one from its top and pushes what it reads, which turned it over.

#### Scenario: A stack inside a record

- **WHEN** a page calls an action that takes `record Undo(Stack<string> Steps)` with `ccc` on top, and the action pops it and answers the record
- **THEN** the action pops `ccc`, and the page reads the one under it at the top of what it is answered
