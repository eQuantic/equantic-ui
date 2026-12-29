## MODIFIED Requirements

### Requirement: A default nothing can supply is said

eqc SHALL refuse the class with EQ1008, an error naming the class, the member and the two ways out,
for each default it takes from an interface compiled into a referenced assembly the runtime does not
provide, for a default that uses a static member of its own generic interface, an operator it applies
included, whose closed type the copy in the class does not have in hand, for one that reaches a `static abstract` or
`static virtual` member through a type parameter, and for one that uses a static of an interface the build writes no
module for. A default that uses any other static of an interface
SHALL be written, and call it on that interface's module, and so SHALL one that reads a constant of its
generic interface, which is one value for every closed type. An operator of a
compiled interface, a number's through `INumber<T>`, SHALL be refused where the default applies it, with EQ2018. A default indexer SHALL be written into the twin as the class's own
indexer is, and not refused.

#### Scenario: A default uses a static member of its interface

- **WHEN** a default calls `private static string Wrap(string text)` of its interface
- **THEN** the build reports nothing, and the class's twin calls `wrap` on the interface's module, as
  .NET does

#### Scenario: A default uses a static member of its generic interface

- **WHEN** `interface ICounted<T> { static int Count; int Next() => ++Count; }` and
  `class Counted : ICounted<int>` relies on `Next`
- **THEN** the build fails with EQ1008, saying which static it uses and to declare `Next` in the class

#### Scenario: A default reaches a static each type has of its own

- **WHEN** `interface IZeroed { static abstract int Zero { get; } static int Two => 2; }`, `interface IReadsZero<T> where
  T : IZeroed { int Get() => T.Zero; }` and `class ReadsZero : IReadsZero<Zeroed>` relies on `Get`
- **THEN** the build fails with EQ1008, saying that each type implements `Zero` for itself and to declare `Get` in the
  class, where it built and `Get()` threw

#### Scenario: A default applies an operator of its generic interface

- **WHEN** `interface IVector<T> { static IVector<T> operator +(IVector<T> a, IVector<T> b) => b; IVector<T> Twice() =>
  this + this; }` and `class Vector : IVector<int>` relies on `Twice`
- **THEN** the build fails with EQ1008, saying to declare `Twice` in the class, and the same default of an interface
  with no type parameter calls the operator on the interface's module

#### Scenario: A default reads a constant of its generic interface

- **WHEN** `interface ICounted<T> { const int Max = 3; int Next() => Max; }` and `class Counted : ICounted<int>` relies
  on `Next`
- **THEN** the build reports nothing, and `Next()` answers 3, as in .NET, where it answered nothing

#### Scenario: A default indexer

- **WHEN** `interface IIndexed { int this[int i] => i * 2; }` and a class relies on it
- **THEN** the build reports nothing, and the class's twin carries the indexer, which answers as in
  .NET

#### Scenario: An interface from another assembly

- **WHEN** a class implements an interface of a referenced assembly and relies on its default
  method `Say()`
- **THEN** the build fails with EQ1008, saying the class relies on that default and to declare `Say`
  in it or keep it out of client code

### Requirement: An interface that declares statics is a module that holds them

eqc SHALL write an interface that declares a static method, field, property or event as a module holding those statics,
as it writes a static class, and a module that reaches one SHALL import it, by whatever spelling the C# uses: the
interface's name, a name with its namespace, an alias or `using static`, for the app's interface and a referenced
project's. A module that only names the interface as a type SHALL NOT import it. The module SHALL hold none of the
interface's instance members, nothing it inherits from the interfaces it extends, and none of its `static abstract` and
`static virtual` ones. A static SHALL be reached on the interface that declares it. A generic interface SHALL keep one
set of statics per closed type, as a static generic class does, and so SHALL one declared in a generic type, whose closed
type is its owner's; a static reached through a type argument known only at run time SHALL be refused with EQ2018. A
generic interface's module SHALL carry its arity in its name (`IResult$1`), so that interfaces of one name and another
arity are modules of their own. A `static abstract` or `static virtual` member, reached through a type parameter, by its
name or by an operator, an app's interface or one of .NET's (`a + b` where `T : INumber<T>`), SHALL be refused with EQ2018, but a
comparison with a null, which asks whether there is a value. An operator of a generic interface SHALL be called on the statics of the closed
type it is of, and a constant SHALL be read off the interface's class, one value for every closed type. A static field
whose name is a case apart from another member's SHALL be held in a slot of its own, as a class's is. A static of an
interface the build writes no module for SHALL be refused, by whatever name reaches it, an interface's that extends it
included.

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

#### Scenario: An interface declared in a generic type

- **WHEN** `class Outer<T> { public interface IIn { static int Count; static void Add() => Count++; } }`, and code calls
  `Outer<int>.IIn.Add()` twice and `Outer<string>.IIn.Add()` once
- **THEN** `Outer<int>.IIn.Count` is 2 and `Outer<string>.IIn.Count` is 1, as in .NET, where both read 3

#### Scenario: Two interfaces of one name

- **WHEN** `interface IResult { bool Ok { get; } }` stands beside `interface IResult<T> : IResult { static string Of(T v)
  => "one" + v; }`, in one file or in two, a class has `where T : IResult`, and a page calls `IResult<int>.Of(1)`
- **THEN** the build succeeds with no EQ1005 and no EQ1006, and the call is made on the module `IResult$1`

#### Scenario: A static each type has of its own

- **WHEN** `interface INum<T> where T : INum<T> { static abstract T Zero { get; } static abstract T operator +(T a, T b);
  static T Make() => T.Zero; static T Twice(T a) => a + a; }` and a page calls `INum<Money>.Make()` or
  `INum<Money>.Twice(m)`
- **THEN** the build fails with EQ2018, once, naming the member, where the page threw

#### Scenario: A number's operator through a type parameter

- **WHEN** `static T Sum<T>(T a, T b) where T : INumber<T> => a + b;` is called in browser-side code
- **THEN** the build fails with EQ2018, naming the operator, where two decimals were joined as texts, `int.MaxValue` and 1 did not
  wrap, and `5 / 2` over two ints was 2.5

#### Scenario: A partial static in two halves

- **WHEN** `partial interface IParts { static partial int Count { get; } static partial int Count { get => 5; } }`
- **THEN** the build succeeds and `IParts.Count` is 5, where it was refused with EQ1007 against itself

#### Scenario: A partial static its defining half starts

- **WHEN** `partial interface IGauge { static partial int Level { get; set; } = 5; static partial int Level { get => field;
  set => field = value * 2; } }`
- **THEN** `IGauge.Level` reads 5, and 8 once it is set to 4, as in .NET

#### Scenario: A static constructor in another file

- **WHEN** one file declares `partial interface ICfg { static int X; }` and another `partial interface ICfg { static
  ICfg() { X = 5; } }`
- **THEN** the build says with EQ1006 that `ICfg` is divided, as it does of a class's halves

#### Scenario: An operator of a generic interface

- **WHEN** `interface IVec<T>` declares `static int Made` and an `operator +` that adds one to it, and code adds two
  `IVec<int>`
- **THEN** `IVec<int>.Made` is 1 and `IVec<string>.Made` is 0, as in .NET, where the first stayed 0

#### Scenario: A field a case apart from a property

- **WHEN** `interface ITally { private static int count; static int Count => count; static void Add() => count += 2; }`,
  and code calls `ITally.Add()` twice
- **THEN** `ITally.Count` is 4, as in .NET, where the build refused the interface with EQ1007

#### Scenario: A static kept on the server, through the name of an interface that crosses

- **WHEN** a `[ServerOnly]` class declares `interface IVault { static string Key() => "k"; }`, `interface IStore :
  Disk.IVault` crosses, and a page calls `IStore.Key()`
- **THEN** the build fails with EQ2010 once, naming `Disk.IVault`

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
