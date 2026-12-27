# Spec delta

## ADDED Requirements

### Requirement: An empty nullable's GetValueOrDefault is its type's zero

`GetValueOrDefault()` with no argument, over a nullable that holds nothing, SHALL answer the default of the value's type as
the `default` keyword answers it, for every type the browser has a zero of, and a new value each time for a struct that is
not readonly.

#### Scenario: A date, an identifier and a character

- **WHEN** `d.GetValueOrDefault().Year` runs over an empty `DateTime? d`, `g.GetValueOrDefault() == Guid.Empty` over an
  empty `Guid? g`, and `(int)c.GetValueOrDefault()` over an empty `char? c`
- **THEN** they answer 1, true and 0, as in .NET, where the browser threw or answered null

#### Scenario: A struct

- **WHEN** `s.GetValueOrDefault().Row` runs over an empty nullable of `struct Spot { public int Row; }`
- **THEN** it answers 0

#### Scenario: A type parameter

- **WHEN** `x.GetValueOrDefault()` runs over an empty `T? x` in a method generic over a struct `T`, called with an `int`, and
  1 is added to the answer
- **THEN** the sum is 1, though the method is not told what `T` is

### Requirement: What a call hands by reference is the caller's variable

A `ref` and an `out` parameter of a method, a constructor, a local function, a lambda and a delegate, of any type, and
the receiver of an extension over `ref`, a classic one's or an extension block's member's, SHALL be the caller's variable:
what the body writes, a member or the whole, SHALL be in that variable at once, whatever else names the variable while the
body runs and however the body ends, and what it reads SHALL be what the variable holds then. The receiver and the index
the variable is reached through SHALL be evaluated once, in the argument's place among the others. No other name that held
the variable's value SHALL change. A body that hands the parameter on SHALL hand on the same variable. An `out` of a
mutable struct or of a tuple SHALL start as its type's zero whatever the variable held. A static member of an extension
block SHALL take no receiver.

A mutable struct or a tuple the body of a call holds by another name than the reference SHALL be one variable with it: the
struct a method runs on and `this` handed by reference, where the reference names the same variable when the call runs, or
a member of it. What is written by one name SHALL be read by the other while
the body runs, and no name outside the call SHALL change. Two forms SHALL be a build error (EQ2008), each with a local to
hand instead: a reference to a variable the held value is a member of, as in `box.Cell.Both(ref box)`, and one handed to a
parameter whose type is a type parameter under a constraint, since the body may change the value through an interface.

#### Scenario: A number and a text

- **WHEN** `public Stepper(ref int n, int by) { n += by; n++; }` runs as `new Stepper(ref at, 4)` over an `at` of 1
- **THEN** `at` is 6, as in .NET, where the browser left it at 1

#### Scenario: A member written, with another name that held the value

- **WHEN** `var old = cell; Refs.Bump(ref cell);` runs a method that adds 5 to `c.Value`, over a `cell` whose `Value` is 1
- **THEN** `cell.Value` is 6 and `old.Value` is 1

#### Scenario: The whole and then a member of it

- **WHEN** a body runs `(c, c.Value) = (put.At, 5)` over its `ref Cell c` and a `put.At` whose `Value` is 1
- **THEN** the caller's `Value` is 5 and `put.At.Value` is 1

#### Scenario: One variable by two names

- **WHEN** `void Mirror(ref int a, ref int b) { a = 3; b += 1; }` runs as `Mirror(ref at, ref at)`
- **THEN** `at` is 4, in a method as in a constructor

#### Scenario: A variable the body reads by its own name

- **WHEN** `Bump(ref At)` runs a method that adds 5 to its `ref Cell c` and then reads the static `At.Value`, which was 1
- **THEN** it reads 6

#### Scenario: A body that throws after it wrote

- **WHEN** a method writes `c.Value = 5` through its `ref` and throws, and the caller catches
- **THEN** the caller's `cell.Value` is 5

#### Scenario: The struct the method runs on

- **WHEN** `void Both(ref Cell o) { Value++; o.Value += 10; Value++; }` runs as `cell.Both(ref cell)` over a `cell` whose
  `Value` is 1, with `old` declared as `var old = cell;`
- **THEN** `cell.Value` is 13 and `old.Value` is 1, where the browser gave `cell` a new value and left the method writing the
  one before it

#### Scenario: Two elements that may be one

- **WHEN** `cells[i].Take(ref cells[j])` runs, once with `i` and `j` at 1 and once with `j` at 0
- **THEN** the first writes one element by both names and the second two, as in .NET

#### Scenario: An in beside a ref of one variable

- **WHEN** `int RefIn(ref Cell a, in Cell b) { a.Value = 9; return b.Value; }` runs as `RefIn(ref cell, in cell)`
- **THEN** it answers 9

#### Scenario: This, and a body that throws

- **WHEN** a struct's method runs `try { Fail(ref this); } catch { }`, whose body writes `c.Value = 7` and throws
- **THEN** `Value` is 7 in the `catch` and after it

#### Scenario: This, and an argument after it that writes the struct

- **WHEN** a struct's method whose `Value` is 1 runs `Raise(ref this, Value++) * 10 + Value`, whose body adds its second
  argument to `c.Value` and answers it
- **THEN** it answers 33

#### Scenario: A value inside the variable handed

- **WHEN** a component runs `box.Cell.Both(ref box)`
- **THEN** the build fails with EQ2008 and says to hand a local

#### Scenario: Handed on

- **WHEN** a constructor hands its `ref Cell c` on to a method that swaps two of them, and another hands its own to its
  base's constructor, which writes `c.Value = 5`
- **THEN** the callers' variables hold what the method and the base's constructor wrote

#### Scenario: Parameters named otherwise

- **WHEN** `delegate void Handed(ref Cell cell, out int before)` holds the lambda `(ref Cell x, out int seen) => …`, and an
  interface's `Move(ref Cell c, out int n)` is answered by `Move(ref Cell cell, out int seen)`, inherited or not
- **THEN** both calls fill the caller's two variables

#### Scenario: A delegate over ref made of a method that only reads

- **WHEN** `delegate int Raised(ref Cell cell)` holds `static int Read(ref readonly Cell c) => c.Value` and is called over a
  `cell` whose `Value` is 3
- **THEN** it answers 3

#### Scenario: The receiver of an extension

- **WHEN** `var cell = put.At; cell.Add(4);` runs `static void Add(this ref Cell c, int by) { c.Value += by; }`, and
  `cells[i++].Add(4)` runs over an array's element
- **THEN** `cell` and the element hold 5, `put.At.Value` is 1, and `i` stepped once

#### Scenario: A property of an extension block that writes its receiver

- **WHEN** `extension(ref Cell c) { public int Stepped { get { c.Value++; return c.Value; } } }` is read as `cell.Stepped`
- **THEN** it answers the stepped value, and `cell` holds it

#### Scenario: A struct's own value

- **WHEN** `public void Go() { new Wrote(ref this); }` runs a constructor that writes `s.X = 4` through its `ref`
- **THEN** the value `Go` was called on holds 4, and another name that held it before does not

### Requirement: A parameter that is only read is the caller's variable too

An `in` and a `ref readonly` parameter of a method, a local function, a lambda and a delegate, and the receiver of an
extension over `in`, a classic one's or an extension block's member's, SHALL read what the caller's variable holds when it
is read, whoever wrote it since the call began: the body by a `ref` or by the variable's own name, a function it calls, or
an argument written after it. The receiver and the index the variable is reached through SHALL be evaluated once, in the
argument's place among the others. A variable in parentheses or in a `checked` or `unchecked` expression is still the
variable. An argument that names no variable (a literal, a constant, a sum, a call's or a property's answer, one a
conversion changes) and one left out, before a named argument too, SHALL be a value of the parameter's own, evaluated once,
when the call is made, and what a generic body writes on it SHALL NOT show in what it was read from. What the body keeps of
a mutable value, or calls a method that writes on, SHALL be a copy, one of a value inside it included. A delegate it holds
SHALL be called by the parameter's name as the one the variable holds then. The `in` of a constructor, an operator, a
conversion and an indexer SHALL take the value the variable holds when the call is made.

#### Scenario: A variable the call also writes

- **WHEN** `int Twice(ref int n, in int m) { n++; var was = m; n++; return was * 10 + m; }` runs as `Twice(ref n, in n)`,
  or as `Twice(ref n, n)`, over an `n` of 1
- **THEN** it answers 23, as in .NET; it answered 11

#### Scenario: A static the body writes by its own name

- **WHEN** `void Read(in Cell cell) { At.Value = 40; Seen = cell.Value; }` runs as `Read(in At)`
- **THEN** `Seen` is 40, as in .NET

#### Scenario: An argument written after it

- **WHEN** `Both(in i, ++i)` and `Both(i + 1, ++i)` run over an `i` of 1, `Both` answering its two parameters
- **THEN** the first answers 2 and 2, and the second 2 and 2, one because `i` is read when the method reads it and the
  other because the sum was made first

#### Scenario: An element whose index the body moves

- **WHEN** `Read(in a[i])` runs a function that steps `i`, writes `a[0]` and answers its parameter, over an `i` of 0
- **THEN** it answers what was written in `a[0]`

#### Scenario: An argument left out

- **WHEN** `int By(in int by = 5) => by * 2;` runs as `By()` and as `By(3)`
- **THEN** they answer 10 and 6

#### Scenario: Arguments left out before one that is named

- **WHEN** `int Mixed(in int a = 1, int b = 2, in int c = 3) => a * 100 + b * 10 + c;` runs as `Mixed(b: 5)` and as
  `Mixed(c: 9, b: 5)`
- **THEN** they answer 153 and 159, as in .NET

#### Scenario: A variable in a checked expression

- **WHEN** `Later(checked(n), () => n = 5)` runs `int Later(in int a, Action change) { change(); return a; }` over an `n` of 1
- **THEN** it answers 5, as in .NET

#### Scenario: A delegate the body calls

- **WHEN** `int Called(in Func<int, int> f, Action change)` calls `f(1)`, runs `change`, which gives the caller's variable
  another function, and calls `f(1)` again
- **THEN** the second call runs the other function, as in .NET

#### Scenario: What a generic body answers of a value no variable holds

- **WHEN** `var a = Same(all[0]); a.Up();` runs `T Same<T>(in T value) => value;` over a list of a mutable struct
- **THEN** the list's element is what it was, as in .NET

#### Scenario: A value kept by a generic body

- **WHEN** `T Kept<T>(in T value, Action change) { var kept = value; change(); return kept; }` runs over a mutable struct
  that `change` writes a member of
- **THEN** it answers the value from before the write, as in .NET

#### Scenario: An extension's receiver that is only read

- **WHEN** `cell.Asked(() => cell.Value = 4)` runs `static int Asked(this in Cell c, Action change) { change(); return c.Value; }`
- **THEN** it answers 4, and over a `new Cell { Value = 2 }` it answers 2

#### Scenario: A collection's Add that takes its element by in

- **WHEN** `new Bag { 1, 2 }` runs over a `Bag` whose `Add(in int item)` keeps the double of what it is given
- **THEN** the bag holds 2 and 4

## MODIFIED Requirements

### Requirement: A method group of a member no twin carries is the delegate its call is

A method group of a member the browser has no twin of, a .NET type's or a package's, SHALL be the
delegate its call is: a function over the method's own parameters, which are the delegate's, whose
body is the call those parameters make, translated as that call is wherever it is written. No argument
the caller of the delegate passes beyond the delegate's parameters SHALL reach the call. The receiver
SHALL be read once, where the delegate is made, and a null one SHALL be refused there, as .NET refuses
to make the delegate: with an ArgumentException for a method .NET calls directly and a
NullReferenceException for a virtual one. A group whose call has no translation SHALL fail the build
with the call's own refusal, reported where the group is written. An `out` or a `ref` parameter of the
method SHALL be the function's, a reference to the variable the delegate is handed.

#### Scenario: A reader handed to Select, in the page's culture

- **WHEN** browser-side code in pt-BR runs
  `new List<string> { "2024-01-15", "2024/01/15 21:30", "01/02/2024" }.Select(DateTime.Parse)` and writes
  each date as `ToString("o")`
- **THEN** the third is the first of February, as in .NET; the index `Select` hands its callback is
  never read as the invariant culture's flag

#### Scenario: A TimeSpan's ToString as a delegate

- **WHEN** browser-side code runs `var t = new TimeSpan(1, 2, 3, 4, 500); Func<string, string> f = t.ToString;
  t = TimeSpan.Zero; return f("g");`
- **THEN** it is `1:2:03:04.5`, as in .NET, written from the value the delegate was made with

#### Scenario: Math.Round as a delegate

- **WHEN** browser-side code runs `Func<double, double> round = Math.Round;` over 0.5, 1.5, 2.5, -0.5 and -1.5
- **THEN** they are 0, 2, 2, -0 and -2, as in .NET

#### Scenario: A null receiver

- **WHEN** browser-side code makes `Func<string> f = s.ToUpper` and `Func<int, bool> g = l.Contains` with
  `s` a null string and `l` a null `IList<int>`
- **THEN** the first throws ArgumentException with "Delegate to an instance method cannot have null
  'this'." and the second NullReferenceException, where each delegate is made

#### Scenario: A group whose call has no translation

- **WHEN** a component writes `Func<string, string, IFormatProvider, TimeSpan> read = TimeSpan.ParseExact`
- **THEN** the build fails with EQ2004 naming `System.TimeSpan.ParseExact` at the group, and the module
  names no `parseExact`

#### Scenario: A group that hands a value back through an out

- **WHEN** a component writes `SpanReader read = TimeSpan.TryParse`, with
  `delegate bool SpanReader(string text, out TimeSpan value)`
- **THEN** the build fails with EQ2004 naming `System.TimeSpan.TryParse`, whose call has no translation, and
  `Reading read = int.TryParse`, whose call has one, fills the variable `read("42", out var n)` hands it, as in .NET

### Requirement: A delegate built with new is the function it is built from

`new D(x)`, where `D` is a delegate type, SHALL be the function `x` is where `x` is a method group or
a lambda. Where `x` is another delegate, it SHALL be a new function over `x`'s `Invoke`, as .NET builds
it, and never `x` itself: `x` read once where the new one is made, and a null `x` refused there with
the ArgumentException .NET throws, whatever `D`'s parameters are.

#### Scenario: Three delegates built with new

- **WHEN** browser-side code runs `var parse = new Func<string, DateTime>(DateTime.Parse);
  var twice = new Func<int, int>(x => x * 2); var again = new Func<int, int>(twice);` and calls each
- **THEN** they answer as in .NET, where `new Func(…)` named a class nothing defines

#### Scenario: A delegate built from another

- **WHEN** browser-side code makes `var g = new Func<int, int>(f);` over a delegate `f`, compares `g == f`,
  points `f` at another function and calls `g`, and builds one over a null delegate
- **THEN** `g == f` is False, `g` calls the `f` it was made over, and the null one throws ArgumentException
  "Delegate to an instance method cannot have null 'this'." where it is made, as in .NET, where `g` was
  `f` itself

#### Scenario: A delegate over ref built from another

- **WHEN** browser-side code makes `var f = new Handed(g)` over a delegate `g` of
  `delegate void Handed(ref Cell cell, out int before)` and calls `f(ref cell, out var n)`
- **THEN** `g`'s body writes `cell` and `n`, as in .NET, where the build failed with EQ2004

### Requirement: An element counted from the end reads its receiver once

An element of an array, a list or a string counted from the end (`a[^n]`) SHALL be read and written with
its receiver evaluated once, then its offset, then the length, as C# evaluates them, whatever writes it
(an assignment, a null-conditional assignment, a compound assignment, an increment, `??=`, a deconstruction), and its offset SHALL be
one value whatever expression it is written as.

#### Scenario: A receiver made by a call

- **WHEN** `int[] Get() { calls++; return arr; }` and `Get()[^1] += 5` runs over `{ 1, 2, 3 }`
- **THEN** the array holds `1,2,8` and `Get` ran once, as in .NET; it ran twice

#### Scenario: An offset written as a sum

- **WHEN** `var a = new[] { 1, 2, 3, 4 }; int i = 1; return a[^(i + 1)];` runs
- **THEN** it answers 3, as .NET does

#### Scenario: An offset that changes the receiver's variable

- **WHEN** `a[^Swap()]` is read, where `Swap` assigns another array to `a` and answers 1
- **THEN** it reads the last element of the array `a` held before `Swap` ran, as in .NET

#### Scenario: An out argument

- **WHEN** `Set(out Get()[^1])` runs, `Set` assigning 9 to its parameter
- **THEN** the last element is 9 and `Get` ran once, before the call, as in .NET

#### Scenario: An await beside a receiver made by a call

- **WHEN** `Get()[^1] = await F()` and `Get()[^(await Offset())]` run in an async method
- **THEN** they answer as .NET does, the await suspending that method; the JavaScript did not parse

#### Scenario: A value that awaits and may not run

- **WHEN** `Get()[^1] ??= await F()` runs over an element that is not null
- **THEN** `F` does not run, as in .NET, and `Get()[^1] += await F()` reads the element before the await

#### Scenario: A Task read beside an await

- **WHEN** `var t = Get()[^(await Offset())]` reads a `Task` from an array
- **THEN** `t` is that Task, as in .NET, unawaited

#### Scenario: An out target after code

- **WHEN** `Put(Swap(), out a[^1])` runs, `Swap` assigning another array to `a`
- **THEN** the element of the array `a` holds after `Swap` ran is written, as in .NET, where the build failed with
  EQ1004

### Requirement: A ref or out argument's element is taken once

An element of an array passed as a `ref` or `out` argument SHALL have its receiver and its position evaluated once, before the call, in the order C# evaluates the arguments, and every read and write of the parameter SHALL go through that one receiver and position, whether the element is counted from the end or from the start.

#### Scenario: A ref element counted from the end

- **WHEN** `Twice(ref Get()[^1])` runs over `{ 1, 2 }`, `Twice` doubling its parameter
- **THEN** the array holds `1,4` and `Get` ran once, as in .NET; it ran twice

#### Scenario: A ref element whose position steps

- **WHEN** `Twice(ref a[i++])` runs over `{ 1, 2, 3 }` with `i` at 0
- **THEN** the array holds `2,2,3` and `i` is 1, as in .NET

#### Scenario: Two ref elements of calls

- **WHEN** `Swap(ref Get()[^1], ref Get()[0])` runs over `{ 1, 2, 3 }`
- **THEN** the array holds `3,2,1` and `Get` ran twice, in order, as in .NET
