## ADDED Requirements

### Requirement: The zero of a type parameter is its argument's in a generic function

C# decides `default(T)`, a slot of `new T[n]` or of `stackalloc T[n]` and what a search leaves when it finds nothing by the
type argument, which the browser does not carry. A generic method, a local function, an extension, an operator and a static method of a generic type
that asks for the zero of a type parameter that may be a value's, itself or through what it calls, SHALL answer the zero of
the argument its caller closes it with, however many generic functions the call goes through, called, handed on as a method
group, or applied where the C# spells no call: a conversion of each element of a loop, of a spread and of a value taken apart,
a comparison of two tuples, and the test `&&` and `||` ask. The static form of an extension block's member SHALL take what the
member takes. Two delegates of a method over the same type arguments SHALL be equal. A type parameter of a method and one of
its type SHALL be told apart where they have one name. A zero that is an object, a struct's, SHALL be another one each time it is asked for, so two slots of an array are two
values. A method that may run in another's place, a virtual one, an override, an interface's and one that implements it, SHALL
take the same zeros as the one a call names. A function that asks for none, and a type parameter constrained to a class,
SHALL take nothing.

Where nothing can tell the zero, the build SHALL refuse the line with EQ2024, naming the type parameter and what to write
instead, and only where the argument is a value's: a static field or property of a generic type that is not static, one for
every closed type in the browser, read or written through a value's closed type, by the code itself, by a base the type closes
or by any method that may run in the place of the one called, whether its first value or a static constructor asks for the
zero; a generic method that answers for one a referenced assembly declares and asks for its own parameter's zero; and a method
that implements an interface's, where the two take different zeros: one a type has from another assembly, and one that answers
for a method of a referenced assembly too.

#### Scenario: An array of a type parameter's

- **WHEN** `T[] Make<T>(int n) => new T[n];` runs as `string.Join(",", Make<int>(3))` and `string.Join(",", Make<bool>(2))`
- **THEN** they answer `0,0,0` and `False,False`, as in .NET, where they answered holes

#### Scenario: The memory a stackalloc takes

- **WHEN** a generic body writes `Span<T> all = stackalloc T[2];` over `bool`, and code writes `stackalloc long[2]`
- **THEN** each slot holds the zero of its type, as in .NET, where it was undefined until written

#### Scenario: An out set to its default

- **WHEN** `void Give<T>(out T value) { value = default; }` runs as `Give(out Cell cell); cell.Value++;`
- **THEN** `cell.Value` is 1, as in .NET, where it threw

#### Scenario: Through another generic function, and as a method group

- **WHEN** `T Through<T>() => Lit<T>();` runs over `int`, and `Func<int> f = Lit<int>;` is called
- **THEN** both answer 0

#### Scenario: A handler taken off again

- **WHEN** `bell.Rang += Bell.Hear; bell.Rang -= Bell.Hear;` runs over `void Hear<T>(T one)`, which compares it with `default(T)`,
  and the event is raised
- **THEN** no handler runs, and `(Action<int>)Bell.Hear == (Action<int>)Bell.Hear` is True, as in .NET

#### Scenario: The static form of a block's member

- **WHEN** `Blocks.Head(new Lister<int>())` runs over `extension<T>(Lister<T> from) { public T Head() => …: default; }`
- **THEN** it answers 0, as `new Lister<int>().Head()` does

#### Scenario: An operator no call spells

- **WHEN** a generic body writes `foreach (Money<T> one in numbers)`, `(a, b) == (a, b)` and `a && b` over a `Money<T>` whose
  conversion and operators ask for `default(T)`
- **THEN** each answers as in .NET

#### Scenario: A value taken apart, and a struct filled one field at a time

- **WHEN** a generic body writes `foreach (var (one, two) in all)`, `var (one, two) = from` or `from is (var one, var two)` over
  an extension's `Deconstruct<T>` that hands `default`, and `Pair<T> held; held.First = one; held.Count = 4;` before it calls a
  method of `held` that answers `default(T)`
- **THEN** each answers the zero of the argument, as in .NET

#### Scenario: A method that runs in another's place

- **WHEN** `IMaker m = new Maker(); m.Make<int>()` runs over `T Make<T>() => default;`, and `m.Made<int>()` over the default
  the interface gives
- **THEN** each answers 0

#### Scenario: A reference and a nullable

- **WHEN** the same functions run over `string`, a class and `int?`
- **THEN** each answers null, as in .NET

#### Scenario: A static nothing tells the type argument of

- **WHEN** a class reads `Tally<int>.Last` over `class Tally<T> { public static T Last; }`
- **THEN** the build fails with EQ2024 at that line, and `Tally<string>.Last` builds

#### Scenario: A static read behind a base or an override

- **WHEN** `class IntKit : Kit<int>` is declared over a `Kit<T>` whose method reads `Tally<T>.Last`, or `reads.Read<int>()` calls a
  virtual method one of whose overrides reads it
- **THEN** the build fails with EQ2024 at the declaration and at the call

## MODIFIED Requirements

### Requirement: An argument a call leaves out is the one C# hands for it

C# fills an argument a call leaves out where the call is written, with the default the member the call is bound to
declares, whichever method runs. A call through an interface, a constrained type parameter's included, of a virtual, an
abstract or an overriding method a derived type may override, and of a delegate SHALL hand that default for each argument
it leaves out, in the parameter's type, a struct's zero included, so the method that runs answers as in .NET whatever
default it declares, or none. A call of a partial method SHALL hand the default of the half that defines it, and a call
that leaves out a caller-info parameter what C# fills it with, save the path of the caller's file (`[CallerFilePath]`),
which is the build machine's: that parameter SHALL take its own default, so no module a page serves names a folder of the
machine that built it. The zero of a type parameter, alone or inside a struct or a tuple, SHALL be
its argument's, which a call in a generic body hands as any other default. A call through `base`, and every other call, whose method
is the one that runs, MAY leave the argument to the method's own default. A call of a member of a .NET type SHALL hand what
it writes.

#### Scenario: An implementation of another default

- **WHEN** `interface IStep { string Go(int by = 1); }` is answered by `class Step : IStep` with
  `public string Go(int by = 2) => "" + by;`, and `IStep x = new Step(); return x.Go() + "|" + new Step().Go();` runs
- **THEN** it answers `1|2`, as in .NET, where it answered `2|2`

#### Scenario: An implementation of no default

- **WHEN** the class answers `IStep` with `public string Go(int by) => "n" + by;`, and `IStep x = new Step(); return x.Go();` runs
- **THEN** it answers `n1`, as in .NET, where it answered `n`

#### Scenario: An override of another default

- **WHEN** `virtual string Go(int by = 1)` of `B` is overridden by `D` with `string Go(int by = 2)`, and
  `B x = new D(); return x.Go() + "|" + new D().Go();` runs
- **THEN** `x.Go()` runs `D`'s method with 1, and `new D().Go()` with 2, as in .NET

#### Scenario: A delegate over a method of another default

- **WHEN** `delegate string Step(int by = 1);` holds `new C().Go`, whose own default is 5, and is called with nothing
- **THEN** `Go` runs with 1, as in .NET

#### Scenario: A partial method

- **WHEN** `public partial string Go(int by = 1);` is implemented by `public partial string Go(int by) => "p" + by;`, and
  `Go()` is called
- **THEN** it answers `p1`, as in .NET

#### Scenario: A caller-info parameter

- **WHEN** `Name([CallerMemberName] string name = "none")` answers `name`, and `Ask()` calls it with nothing
- **THEN** it answers `Ask`, as in .NET, where it answered `none`

#### Scenario: The zero of an open type parameter

- **WHEN** `string Put<T>(IBox<T> b) => b.Put();` runs over `IBox<T>.Put(T v = default)`, answered by a class that closes
  `T` as `long` and declares `long v = 0`
- **THEN** the method runs with the 0 the call hands, as in .NET, and with a class for `T` it runs with null

#### Scenario: The path of the caller's file

- **WHEN** `At([CallerFilePath] string path = "here")` is called with nothing, straight, through an interface, or as an
  indexer's key
- **THEN** the module holds `here`, and no path of the machine that built it

#### Scenario: A call of the method it names

- **WHEN** a method that is neither virtual nor an interface's is called with an optional argument left out
- **THEN** the call is written with the arguments it gives, and the method takes its own default
