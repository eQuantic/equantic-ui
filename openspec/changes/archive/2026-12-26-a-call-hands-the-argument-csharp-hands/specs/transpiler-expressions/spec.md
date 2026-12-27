## ADDED Requirements

### Requirement: An argument a call leaves out is the one C# hands for it

C# fills an argument a call leaves out where the call is written, with the default the member the call is bound to
declares, whichever method runs. A call through an interface, a constrained type parameter's included, of a virtual, an
abstract or an overriding method a derived type may override, and of a delegate SHALL hand that default for each argument
it leaves out, in the parameter's type, a struct's zero included, so the method that runs answers as in .NET whatever
default it declares, or none. A call of a partial method SHALL hand the default of the half that defines it, and a call
that leaves out a caller-info parameter what C# fills it with, save the path of the caller's file (`[CallerFilePath]`),
which is the build machine's: that parameter SHALL take its own default, so no module a page serves names a folder of the
machine that built it. The zero of a type parameter that may be a value's, alone or inside a struct or a tuple, is
known by the closed type alone, which the browser does not carry, so a call in a generic body SHALL leave it to the
default of the method that runs. A method that closes the type as a reference's and declares a default other than null MAY
answer with that default. A call through `base`, and every other call, whose method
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
- **THEN** the method runs with its own 0, as in .NET

#### Scenario: The path of the caller's file

- **WHEN** `At([CallerFilePath] string path = "here")` is called with nothing, straight, through an interface, or as an
  indexer's key
- **THEN** the module holds `here`, and no path of the machine that built it

#### Scenario: A call of the method it names

- **WHEN** a method that is neither virtual nor an interface's is called with an optional argument left out
- **THEN** the call is written with the arguments it gives, and the method takes its own default
