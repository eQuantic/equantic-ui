# transpiler-interfaces Specification

## Purpose
What eqc does with a C# interface, which has no JavaScript form: the type erases, and what a class
takes from it has to be written into the class's twin.

## Requirements

### Requirement: A class keeps the default interface members it relies on

eqc SHALL write every default interface member a class takes without declaring it into the class's
twin, as the class's own member, whichever emitter writes the class: a plain class, a record, a
struct or a component. A default property, indexer, method and event SHALL each be written, an
event's `add` and `remove` as the class's own event's accessors are, so a subscription through the
interface runs the default's accessor. The implementation SHALL be the one C# picks for the class. A
member whose implementation a base class takes too SHALL be left to the base class's twin, and one the
base class answers with a less specific default SHALL be written into the class's twin, over the base's.

#### Scenario: A default property and a default method

- **WHEN** `record Circle(double R) : IShape` declares `Name` and `Area()`, and `IShape` declares
  `int Sides => 0;` and `string Describe() => Name + ":" + Area() + ":" + Sides;`
- **THEN** `((IShape)new Circle(2)).Describe()` answers `circle:12:0` in the browser, as in .NET

#### Scenario: A member the class declares wins

- **WHEN** `record Square(double S) : IShape` declares `int Sides => 4;`
- **THEN** `((IShape)new Square(3)).Describe()` answers `square:9:4`, and the twin has one `sides`

#### Scenario: A derived interface overrides a base interface's default

- **WHEN** `interface ILabelled : IShape` declares `string IShape.Describe() => "[" + Name + "]";`
  and `record Tag(string Text) : ILabelled`
- **THEN** `((IShape)new Tag("x")).Describe()` answers `[x]`

#### Scenario: A derived class takes a more specific default than its base

- **WHEN** `interface ILoudSpeaker : ISpeaker` declares `string ISpeaker.Speak() => "LOUD";`,
  `record SoftSpeaker : ISpeaker` takes `ISpeaker`'s default `Speak()`, and
  `record LoudSpeaker : SoftSpeaker, ILoudSpeaker`
- **THEN** `((ISpeaker)new LoudSpeaker()).Speak()` answers `LOUD`, and
  `((ISpeaker)new SoftSpeaker()).Speak()` answers `soft`

#### Scenario: A default calls a private member of its interface

- **WHEN** `IGreeter.Greet()` calls `private string Wrap(string text)` of the same interface
- **THEN** `((IGreeter)new Greeter("ana")).Greet()` answers `<hi ana>`

#### Scenario: A base record named without arguments

- **WHEN** `record GreetBase : IGreet` declares `int N`, and `record GreetDerived : GreetBase;`
- **THEN** `((IGreet)new GreetDerived()).Hello()` answers `hi`, and `new GreetDerived() is GreetBase`
  is true

#### Scenario: A record with no member of its own

- **WHEN** `record Nobody : IGreet;` and `IGreet` declares only `string Hello() => "hi";`
- **THEN** `((IGreet)new Nobody()).Hello()` answers `hi`

#### Scenario: An optional parameter and a setter

- **WHEN** a default method declares `string Mark(string suffix = "!")`, and a default property
  `int Half { get => Width / 2; set => Width = value * 2; }`
- **THEN** `Mark()` answers `m!`, and setting `Half` to 5 leaves `Width` at 10

#### Scenario: A default indexer

- **WHEN** `interface IIndexed { int this[int i] => i * 3; }` and `record Tripler : IIndexed;`, or
  `interface IShelf { string this[int i] => "shelf " + i; }` and `class Shelf : IShelf { }`
- **THEN** `((IIndexed)new Tripler())[3]` answers `9` and `((IShelf)new Shelf())[4]` answers
  `shelf 4`, as in .NET

#### Scenario: A default event

- **WHEN** `interface ITicker` declares `List<Action<int>> Handlers { get; }`,
  `event Action<int> Ticked { add { Handlers.Add(value); } remove { Handlers.Remove(value); } }` and
  `void Tick(int n)`, which calls each handler; a class, a record, a struct, a component and a class
  derived from a class each take it; and the code runs `var sum = 0; ITicker t = …; Action<int> add = n
  => sum += n; t.Ticked += add; t.Ticked += n => sum += n * 10; t.Tick(2); t.Ticked -= add; t.Tick(3);
  return sum + "|" + t.Handlers.Count;`
- **THEN** each answers `52|1`, as in .NET, where the browser answered `0|0`

#### Scenario: A derived interface's default event wins

- **WHEN** `interface ILoud : ITicker` declares `event Action<int> ITicker.Ticked` whose `add` wraps the
  handler to multiply by 100 and whose `remove` clears the list, and `class Siren : ILoud` runs the same code
- **THEN** it answers `2200|0`, as in .NET

### Requirement: Two members on one name are refused

eqc SHALL refuse with EQ1007 a class that takes two defaults which lower to one name, from different
interfaces, or a default and an instance member the class declares under that name, since the twin
holds one member per name. It SHALL refuse the same pairs along the class chain, which holds one
member per name too: a member the class declares on the name of a default or helper a base class
takes, unless the member implements that default's interface member for the class; a default the
class takes on the name of a member a base class declares; and a default the class takes on the name
of a default a base class takes for a different interface member. A default event SHALL take the two
names its accessors are written under, and not its own: a member on the event's name is no clash, and
two default events on one name are.

#### Scenario: Two interfaces, one name

- **WHEN** `IAlpha` and `IBeta` each declare `string Mark()` with a body, and `class Doubled : IAlpha, IBeta`
- **THEN** the build fails with EQ1007, naming both defaults

#### Scenario: An explicit implementation beside another interface's default

- **WHEN** `class Twice : IOne, ITwo` declares `string IOne.M() => "one";` and `ITwo` declares
  `string M() => "two";`
- **THEN** the build fails with EQ1007, naming the explicit implementation and the default

#### Scenario: A derived member on the name of its base's default

- **WHEN** `class ChainBase : IChained` takes the default `string Mark()`, and
  `class ChainDerived : ChainBase` declares `public int Mark;`
- **THEN** the build fails with EQ1007, naming the field and the default its base takes

#### Scenario: A derived member that re-implements the interface

- **WHEN** `record MarkedBase : IMarked` takes the default `string Mark()`, and
  `record Remarked : MarkedBase, IMarked` declares `public string Mark() => "r";`
- **THEN** the build reports nothing, `((IMarked)new Remarked()).Mark()` answers `r`, and
  `((IMarked)new MarkedBase()).Mark()` answers `m`

#### Scenario: A method on a default event's name

- **WHEN** `interface IChime` declares a default `event Action Rang` with accessors, and
  `class Ringing : IChime` declares `public string Rang() => "r";`, which C# compiles
- **THEN** the build reports nothing, and the twin holds `rang()` beside the event's add and remove

#### Scenario: Two default events on one name

- **WHEN** `IA` and `IB` each declare a default `event Action E` with accessors, and `class Both : IA, IB`,
  which C# compiles, taking both
- **THEN** the build fails with EQ1007, naming both defaults

### Requirement: A class takes the SDK's defaults from the runtime

For a default of an interface the runtime provides (the SDK's vocabulary: `IAppTheme`,
`ICodeLanguage`, `ICodeCompletionProvider`), which an app compiles against as metadata, eqc SHALL
write a member that delegates to the runtime's copy of that default, and the runtime SHALL carry a
copy of every default of every such interface. An interface the runtime provides SHALL be a public
interface of one of the assemblies it provides, not any interface that shares their namespaces.

#### Scenario: An app's language relies on the default rules

- **WHEN** an app's `class Words : ICodeLanguage` declares `Name` and `Tokenize` and not `Rules`
- **THEN** its twin has `get rules() { return ICodeLanguage.rules(this); }`, which answers the rules
  whose indent width is 4, as `CodeLanguageRules.Default` does, and the build reports nothing

#### Scenario: Another assembly's interface in the vocabulary's namespace

- **WHEN** a referenced assembly that is not the SDK's declares `namespace eQuantic.UI.Code` and in it
  `interface IForeignLanguage { string Greet() => "hi"; }`, and an app's class implements it
- **THEN** the build fails with EQ1008 for `Greet`, and the twin delegates nothing to the runtime

#### Scenario: The SDK gains a default

- **WHEN** a public interface of the vocabulary gains a member with a body
- **THEN** the test listing the vocabulary's defaults fails until the runtime carries a copy of it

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

### Requirement: An explicit implementation holds its member's name once

An explicit interface implementation SHALL be written under the name of the interface member it
implements, which every call through the interface reaches, a call through a constrained type parameter
included. One whose body hands back what the member holding its name answers (a method of the same
object called with its own parameters passed through as they came, or a property of it read, cast to an
interface or not, and a property's setter writing what its getter reads, through no member a derived
type can override on the way, and handing back the value as it was, neither widened, boxed into a copy
nor cast down, an `out` and a `ref` handed on with their own keyword included, and an array handed
between a `params` parameter and a plain one, each the array it is, with no async body, a server action's stub or a member
kept on the server ending it, and whatever defaults the two declare, since a call through the interface hands the
interface's) SHALL NOT be written, so that
member answers every call through each interface, as they answer alike in .NET, and a method of the
type's own it hands off to SHALL keep its name. A component's explicit implementation beside a method of
its name SHALL be written with it. eqc SHALL refuse with EQ1007, naming both members and the interfaces,
what else its twin would hold on the name of an explicit implementation it writes: another one the type
writes under that name (two interfaces' members of one name, or one interface over two type arguments,
static ones too), a property, an event or an override the type declares on that name (a static field
beside an explicit static of its name moving to a slot of its own instead), a member a base
the source declares holds on it (an abstract method's included), unless that is the base's explicit
implementation of the same interface member, which the type re-implements, and a name the runtime reads
of every object (`equals`, `getHashCode`, `toString`).

#### Scenario: Two interfaces of one name, one handing off to the other

- **WHEN** `class Forwarded : IFoo, IBar` declares `string IFoo.Run() => "foo";` and
  `string IBar.Run() => ((IFoo)this).Run();`, and `IFoo foo = f; IBar bar = f; return foo.Run() + "|" + bar.Run();`
- **THEN** it answers `foo|foo`, as .NET does, where the second `run()` was written over the first and
  called itself until the stack overflowed

#### Scenario: An implicit method that answers one interface beside an explicit one that hands off to it

- **WHEN** `class Mixed : IFoo, IBar` declares `public string Run() => "own";` and
  `string IFoo.Run() => Run();`, and `m.Run() + "|" + foo.Run() + "|" + bar.Run()` runs over it
- **THEN** it answers `own|own|own`, as .NET does, where the build refused `Mixed` with EQ1007

#### Scenario: An explicit property beside the type's own, which it reads

- **WHEN** `class Held : IVal, IOther` declares `public int Value => 5;` and `int IVal.Value => Value;`
- **THEN** `h.Value`, `((IVal)h).Value` and `((IOther)h).Value` answer `5|5|5`, as .NET does, where the
  explicit getter, written last, read itself

#### Scenario: An out handed on under another name

- **WHEN** `class Outs : IOut` declares `public void Run(out int value) { value = 42; }` and
  `void IOut.Run(out int result) => Run(out result);`, and both are called
- **THEN** both variables hold 42, as in .NET, and the type is not refused

#### Scenario: Two interfaces of one name, each with an answer of its own

- **WHEN** `class Both : IFoo, IBar` declares `string IFoo.Run() => "foo";` and `string IBar.Run() => "bar";`
- **THEN** the build fails with EQ1007 at `IBar.Run`, naming `IFoo.Run()` and `IBar.Run()` and the
  hand-off `string IBar.Run() => ((IFoo)this).Run();`, where both calls answered `bar`

#### Scenario: An explicit implementation on the name of a base's method

- **WHEN** `class Derived : Base, IFoo` declares `string IFoo.Run() => "foo";` over
  `class Base { public string Run() => "base"; }`
- **THEN** the build fails with EQ1007, naming `Base.Run()`, where `((Base)d).Run()` answered `foo`

#### Scenario: A re-implementation of a base's explicit implementation

- **WHEN** `class Again : First, IFoo` declares `string IFoo.Run() => "again";` over
  `class First : IFoo { string IFoo.Run() => "first"; }`
- **THEN** the build reports nothing

#### Scenario: A component's method beside an explicit implementation of its name

- **WHEN** a component declares `public string Name() => "own";` and
  `string INamedThing.Name() => "interface";`, and its `Build` calls both
- **THEN** its twin writes `name$1()` and `name()`, where the parser dropped the second it met and the
  twin called the one it dropped

#### Scenario: A static field beside an explicit static of its name

- **WHEN** `class Made : IMake3` declares `public static string Make = "field";` and
  `static string IMake3.Make() => "interface";`
- **THEN** the build succeeds, the field written in a slot of its own (`make$`) and the explicit
  implementation under `make`

#### Scenario: A params array handed on to a plain one

- **WHEN** `class Both : ICounts, IPlain` declares `int ICounts.Many(params int[] xs) => ((IPlain)this).Many(xs);` and
  `int IPlain.Many(int[] xs) => xs.Length;`, and `((ICounts)new Both()).Many(1, 2)` runs
- **THEN** the build succeeds and it answers 2, as in .NET, where it failed with EQ1007

#### Scenario: A hand-off to a method of another default

- **WHEN** `class Step : IStep` declares `public string Go(int by = 2) => "r" + by;` and `string IStep.Go(int by) => Go(by);`
  over an interface whose default is 1, and `IStep x = new Step(); return x.Go() + "|" + new Step().Go();` runs
- **THEN** it answers `r1|r2`, as in .NET, the twin holding one `go`, where it answered `r2|r2`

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

### Requirement: A dictionary's members over a pair hold names of their own

The `Add` and the `Remove` that `ICollection<KeyValuePair<K, V>>` declares SHALL hold names of their own on the twin of a class that
is an `IDictionary<K, V>`, public or explicit, apart from the `Add` and the `Remove` over a key, so the class builds and each call
reaches the member C# binds. Where one of them answers another interface's member too, the build SHALL fail with EQ1007, since a
call through that interface would reach the one over a key.

#### Scenario: A class that implements IDictionary whole

- **WHEN** `class Both : IDictionary<string, int>` declares `Add(string, int)`, `Add(KeyValuePair<string, int>)`, `Remove(string)` and
  `Remove(KeyValuePair<string, int>)`, and each is called through `IDictionary<string, int>`
- **THEN** the build succeeds and each call reaches its own member, as in .NET, where the build failed with EQ1007

#### Scenario: A pair added through ICollection

- **WHEN** `ICollection<KeyValuePair<string, int>> pairs = both; pairs.Add(new("a", 1));` runs
- **THEN** `Add(KeyValuePair<string, int>)` runs, as in .NET

#### Scenario: A pair added through an interface of the app's

- **WHEN** a class that is an `IDictionary<string, int>` answers `void ISink.Add(KeyValuePair<string, int> item)` with the same
  public method that adds a pair
- **THEN** the build fails with EQ1007, naming the class and the interface's member, where the call through `ISink` ran
  `Add(string, int)` with the pair as its key
