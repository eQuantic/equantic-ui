## ADDED Requirements

### Requirement: An interface that declares statics is a module that holds them

eqc SHALL write an interface that declares a static method, field, property or event as a module holding those statics,
as it writes a static class, and a module that reaches one SHALL import it, by whatever spelling the C# uses: the
interface's name, a name with its namespace, an alias or `using static`, for the app's interface and a referenced
project's. A module that only names the interface as a type SHALL NOT import it. The module SHALL hold none of the
interface's instance members, nothing it inherits from the interfaces it extends, and none of its `static abstract` and
`static virtual` ones. A static SHALL be reached on the interface that declares it. A generic interface SHALL keep one
set of statics per closed type, as a static generic class does, and a static reached through a type argument known only
at run time SHALL be refused with EQ2018. A static of an interface the build writes no module for SHALL be refused.

#### Scenario: A factory on the contract it builds

- **WHEN** `interface IShape { static IShape Of(int n) => new Dot(n); int N { get; } }`, and another class returns
  `IShape.Of(3).N`
- **THEN** it answers 3, as in .NET, where the page threw `IShape is not defined`

#### Scenario: A static reached through a derived interface's name

- **WHEN** `interface ISquare : IShape` and code calls `ISquare.Of(7)`, sets `ISquare.Seen = 5` and reads `IShape.Seen`
- **THEN** the call answers `IShape`'s, and the read answers 5

#### Scenario: Two closed types of one generic interface

- **WHEN** `interface IGen<T>` declares `static List<T> All { get; }` and `static T Keep(T v)`, and code keeps two values
  through `IGen<int>`
- **THEN** `IGen<int>.All.Count` is 2 and `IGen<double>.All.Count` is 0

#### Scenario: The module holds the statics alone

- **WHEN** an interface declares `static string Of(int n)`, two instance overloads that take a `FileStream`, and a
  `static abstract` property
- **THEN** the build succeeds, and the module holds `of` alone

#### Scenario: A value typed as the interface

- **WHEN** `interface IStore { static string Load(string path) => File.ReadAllText(path); int Count { get; } }`, and a
  class of the browser's holds an `IStore` in a field and reads its `Count`
- **THEN** the build succeeds, and writes no module for `IStore`

#### Scenario: A default the interface inherits

- **WHEN** `interface IShape { string Show() => "a"; }` and `interface ISquare : IShape { new string Show(); static
  string Side() => "s"; }`, and a page calls `ISquare.Side()`
- **THEN** the build succeeds, and `ISquare`'s module holds `side` alone

#### Scenario: A default raises a static event of its interface

- **WHEN** `interface IBell { static event Action<int>? Rang; void Ring(int n) => Rang?.Invoke(n); }`, a class takes the
  default, and code subscribes through `IBell.Rang += h`
- **THEN** `Ring(3)` calls `h`, as in .NET

#### Scenario: An interface no page reaches

- **WHEN** an interface's static reads a file, and only server code calls it
- **THEN** the build writes no module for it and reports nothing

#### Scenario: A compiled interface's static

- **WHEN** a class calls a static of an interface compiled into a referenced assembly
- **THEN** the build fails with EQ2004, naming the member

## MODIFIED Requirements

### Requirement: A default nothing can supply is said

eqc SHALL refuse the class with EQ1008, an error naming the class, the member and the two ways out,
for each default it takes from an interface compiled into a referenced assembly the runtime does not
provide, for a default that uses a static member of its own generic interface, whose closed type the
copy in the class does not have in hand, and for one that uses a static of an interface the build
writes no module for. A default that uses any other static of an interface SHALL be written, and call
it on that interface's module. A default indexer SHALL be written into the twin as the class's own
indexer is, and not refused.

#### Scenario: A default uses a static member of its interface

- **WHEN** a default calls `private static string Wrap(string text)` of its interface
- **THEN** the build reports nothing, and the class's twin calls `wrap` on the interface's module, as
  .NET does

#### Scenario: A default uses a static member of its generic interface

- **WHEN** `interface ICounted<T> { static int Count; int Next() => ++Count; }` and
  `class Counted : ICounted<int>` relies on `Next`
- **THEN** the build fails with EQ1008, saying which static it uses and to declare `Next` in the class

#### Scenario: A default indexer

- **WHEN** `interface IIndexed { int this[int i] => i * 2; }` and a class relies on it
- **THEN** the build reports nothing, and the class's twin carries the indexer, which answers as in
  .NET

#### Scenario: An interface from another assembly

- **WHEN** a class implements an interface of a referenced assembly and relies on its default
  method `Say()`
- **THEN** the build fails with EQ1008, saying the class relies on that default and to declare `Say`
  in it or keep it out of client code
