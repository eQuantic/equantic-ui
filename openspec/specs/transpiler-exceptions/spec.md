# transpiler-exceptions Specification

## Purpose
How eqc lets C# throw and catch in the browser as .NET does: an exception carries its .NET types,
a catch clause takes the exception its type names and its filter accepts, in C#'s order, and a
rethrow rethrows the exception caught.

## Requirements

### Requirement: An exception carries its .NET type

A .NET exception in the browser SHALL carry the .NET types it is, the most derived first and
`System.Exception` last. `new T(…)` for an exception type, decided by T's symbol whatever its name and
including an app's own class and the target-typed `new(…)`, SHALL build one with T's chain, and an
exception the runtime throws on .NET's behalf SHALL be of the type .NET throws for the same operation.
A JavaScript `TypeError` SHALL read as a `NullReferenceException`, and any other error without a chain
as an `Exception` and nothing more specific. A `throw` of a null SHALL throw a `NullReferenceException`, whatever a `!` says of
it. A type pattern, a switch arm and an `as` over an exception
type SHALL test that type.

#### Scenario: A type pattern over exceptions

- **WHEN** `Exception e = new ArgumentNullException("p"); return $"{e is ArgumentException}{e is InvalidOperationException}{e is Exception}";` runs
- **THEN** it answers `TrueFalseTrue`, as .NET does

#### Scenario: An overflow the runtime throws

- **WHEN** `int m = int.MaxValue; try { return checked(m + 1); } catch (DivideByZeroException) { return 1; } catch (ArithmeticException) { return 2; }` runs
- **THEN** it answers 2, as .NET does

#### Scenario: A null that is thrown

- **WHEN** `try { Exception? x = null; throw x!; } catch (InvalidOperationException) { return 1; } catch (NullReferenceException) { return 2; }` runs in an
  app, where nullable is on
- **THEN** it answers 2, as .NET does, where the null went out as it was and no clause took it

#### Scenario: A member read through null

- **WHEN** `string s = null; try { return s.Length; } catch (ArgumentException) { return 1; } catch (NullReferenceException) { return 2; }` runs
- **THEN** it answers 2, as .NET does

#### Scenario: A null argument a .NET method refuses by name

- **WHEN** `DateTime.Parse(null!)`, `string.Format(format, 1)` with a null `format`, or
  `new string((char[])null!, 0, 0)` runs inside `try` with clauses for `NullReferenceException` and
  `ArgumentNullException`
- **THEN** the `ArgumentNullException` clause takes it, its message naming the parameter as .NET's
  does, where reading the argument through null threw a NullReferenceException

#### Scenario: An exception class of the app's own

- **WHEN** `class GateClosedException : InvalidOperationException` is thrown and caught by
  `catch (ArgumentException) { … } catch (GateClosedException e) { return e.Message; }`
- **THEN** the second clause takes it and answers its message, as .NET does

### Requirement: A catch clause takes the exception its type names

The catch clauses of a `try` SHALL be tried in order, as C# tries them: the first whose type takes the
exception, its own type or one derived from it, and whose filter, if any, answers true, SHALL run, and
an exception no clause takes SHALL be thrown on. A clause with no type, or of `System.Exception`, SHALL
take every exception.

#### Scenario: Two clauses

- **WHEN** `try { throw new ArgumentException("x"); } catch (InvalidOperationException) { return 1; } catch (ArgumentException) { return 2; }` runs
- **THEN** it answers 2, as .NET does, where the module did not parse

#### Scenario: A type that does not match

- **WHEN** `try { try { throw new ArgumentException("x"); } catch (InvalidOperationException) { return 1; } } catch (Exception) { return 2; }` runs
- **THEN** it answers 2, as .NET does, where the inner clause took the exception and answered 1

### Requirement: A filter decides whether its clause takes the exception

A clause's `when` filter SHALL run when the clause's type takes the exception, with the clause's
variable bound, and SHALL decide whether the clause takes it. A filter that throws SHALL answer false,
and the exception it was asked about SHALL go on to the next clause. The variables a filter declares
SHALL be declared, and its clause's block SHALL read them.

#### Scenario: A filter that refuses

- **WHEN** `try { try { throw new Exception("a"); } catch (Exception e) when (e.Message == "b") { return 1; } } catch (Exception) { return 2; }` runs
- **THEN** it answers 2, as .NET does, where the filter was dropped and the inner clause answered 1

#### Scenario: A filter that declares a variable

- **WHEN** `try { throw new FormatException("12"); } catch (Exception e) when (int.TryParse(e.Message, out var n)) { return n; }` runs
- **THEN** it answers 12, as .NET does

#### Scenario: A filter that throws

- **WHEN** `Exception x = null; try { try { throw new InvalidOperationException("a"); } catch (Exception e) when (x.Message == "z") { return "first"; } } catch (InvalidOperationException e) { return "outer:" + e.Message; }` runs
- **THEN** it answers `outer:a`, as .NET does

### Requirement: A rethrow rethrows the exception caught

`throw;` SHALL rethrow the exception its clause caught, whatever the clause's variable has been
assigned since.

#### Scenario: A rethrow after the variable is reassigned

- **WHEN** `try { try { throw new Exception("a"); } catch (Exception e) { e = new Exception("b"); throw; } } catch (Exception e) { return e.Message; }` runs
- **THEN** it answers `a`, as .NET does, where `throw;` was a SyntaxError

### Requirement: An exception's object initializer is applied once it is built

`new T(…) { … }` for an exception type SHALL build the exception with T's chain, as any construction
of T does, and SHALL then apply the object initializer to it as a record's is applied: each member
it names is assigned, in the order it is written, after the exception is built.

#### Scenario: A field set by an initializer

- **WHEN** `class Failure : Exception { }`, `class Retry : Failure { public int Attempts; }` and
  `new Retry { Attempts = 3 }`
- **THEN** its `Attempts` is `3`, and it is a `Failure`, as in .NET

#### Scenario: Two members, each evaluated after the exception is built

- **WHEN** `class Coded : Exception { public int Code; public string Hint { get; set; } }` and
  `new Coded { Code = 4, Hint = "retry" }`
- **THEN** its `Code` is `4` and its `Hint` is `retry`, as in .NET

### Requirement: A framework exception's message is composed as .NET composes it

A framework exception built in C# SHALL take its message from the argument its constructor binds to
`message`, or, where none or null was given, the text .NET writes for that constructor, read from
.NET itself, and SHALL end it as .NET ends it: the parameter's name as ` (Parameter 'x')`, then the
actual value and a disposed object's name on lines of their own. Its `ParamName`, `ActualValue`,
`InnerException`, `ObjectName` and a type initializer's `TypeName` SHALL read what the constructor was
handed, and an aggregate's `InnerException`, the runtime's own included, SHALL be its first inner one.

#### Scenario: A parameter's name alone

- **WHEN** `new ArgumentNullException("x").Message` is read
- **THEN** it is "Value cannot be null. (Parameter 'x')", as in .NET, where it was "x"

#### Scenario: A message and a parameter's name

- **WHEN** `new ArgumentException("bad", "x").Message` is read
- **THEN** it is "bad (Parameter 'x')", as in .NET

#### Scenario: No message

- **WHEN** `new InvalidOperationException().Message` is read
- **THEN** it is "Operation is not valid due to the current state of the object.", as in .NET

#### Scenario: A type's own text, where its base has another

- **WHEN** `new TaskCanceledException().Message` is read
- **THEN** it is "A task was canceled.", as in .NET, where it was its base's "The operation was
  canceled."

#### Scenario: Two constructors of one type

- **WHEN** `new SystemException().Message` and `new SystemException(null).Message` are read
- **THEN** they are "System error." and "Exception of type 'System.SystemException' was thrown.", as
  in .NET

#### Scenario: A type initializer's null name

- **WHEN** `new TypeInitializationException(null, null).Message` is read
- **THEN** it is "The type initializer for '' threw an exception.", as in .NET, and `TypeName` reads
  the name a type initializer was given

#### Scenario: Eleven inner exceptions

- **WHEN** `new AggregateException(e0, …, e10).Message` is read
- **THEN** it ends with the eleven inner messages, as in .NET, where the eleventh argument was left
  in the generated code as text

#### Scenario: The aggregate a cancellation throws

- **WHEN** a cancellation's callbacks throw and `InnerException` is read from the aggregate it throws
- **THEN** it is the first exception gathered, as in .NET, where it was undefined

#### Scenario: The parameter's name as a member

- **WHEN** `ParamName` is read from `new ArgumentException("bad", "x")`
- **THEN** it is "x", as in .NET

### Requirement: A null argument is answered as .NET answers it

A BCL member eqc translates SHALL answer a null argument as .NET answers it: where .NET refuses the
null, with an `ArgumentNullException` naming the parameter, the browser SHALL refuse it with that type,
that `ParamName` and .NET's message, and where .NET takes the null, the browser SHALL answer what .NET
answers. The conformance suite SHALL call every member of the translated surface, derived from the BCL
audit's committed record and never listed by hand, with a null for each of its reference parameters,
on both sides, and SHALL fail on a probe that answers otherwise and is not in its committed list of
gaps. That list SHALL only shrink, and each of its entries SHALL say why .NET's answer is out of reach
there.

#### Scenario: A LINQ selector that is null

- **WHEN** `var a = new List<int> { 1 }; Func<int, int> f = null; try { return a.Max(f).ToString(); } catch (ArgumentNullException e) { return e.ParamName; }` runs
- **THEN** it answers "selector", as .NET does, where the selector was called through null and the
  `NullReferenceException` went past the clause

#### Scenario: A sequence its operator names

- **WHEN** `var a = new List<int> { 1 }; HashSet<int> b = null; try { return a.Concat(b).Count().ToString(); } catch (ArgumentNullException e) { return e.ParamName; }` runs
- **THEN** it answers "second", as .NET does, where every sequence was refused as "source"

#### Scenario: A null compared

- **WHEN** `object o = null; bool b = false; return b.CompareTo(o);` runs
- **THEN** it answers 1, as .NET does, where it answered -1

#### Scenario: A constructor's own parameter

- **WHEN** `string text = null; try { return new Guid(text).ToString(); } catch (ArgumentNullException e) { return e.ParamName; }` runs
- **THEN** it answers "g", as .NET does, where it answered Parse's "input"

#### Scenario: A gap the list does not know

- **WHEN** a member of the translated surface answers a null otherwise than .NET, and its probe is not
  in `null-argument-gaps.baseline.txt`
- **THEN** `NullArgumentConformanceTests` fails, naming the probe, what each side did and the
  JavaScript eqc wrote

#### Scenario: A gap that closes

- **WHEN** a probe the list names answers as .NET does
- **THEN** the suite fails until the entry leaves the list, regenerated with
  `EQ_UPDATE_NULL_ARGUMENT_BASELINE=1`

### Requirement: An exception class of the app's is a class

An exception class an app declares SHALL be a class in the browser, as any class of the app's is, one
declared inside another type included, its twin named by its owner: its fields, its properties and
their initializers, its constructors and their bodies, and its methods SHALL be its own. Over an exception of .NET's, its base call, explicit or
implicit, SHALL hand what a `new` of that type hands: the message bound to the constructor's `message`,
or, where none or null was given, the text that constructor writes, and what it takes besides, each by
its parameter, every argument evaluated in the order it is written; `Message`, `InnerException` and
`ParamName` SHALL answer them as they answer for that type. A message still missing SHALL answer .NET's
default, `Exception of type '<its name>' was thrown.`, the type named as .NET names it at run time
(``App.Failed`1[System.Int32]``, `App.Outer+Inner`), and a member the class declares under the name of
one of the base's, an override of `Message` or of `ParamName` and a `Name` of its own, SHALL answer for
it. An exception of the class SHALL carry its .NET types, a derived class's its own and a constructed
generic class's those of its construction from before its constructor's body runs, which a typed
`catch`, a type pattern and an `as` read.

#### Scenario: Its members

- **WHEN** `class Failure : Exception { public int Code = 7; public List<int> Ids { get; } = new();
  public Failure() : base("failed") { Ids.Add(1); } public string Describe() => "f" + Code + ":" + Ids.Count; }`
- **THEN** `new Failure().Code` is `7`, `new Failure().Describe()` is `f7:1` and
  `new Failure().Message` is `failed`, as in .NET, where they were null, a throw and the empty string

#### Scenario: An inner exception

- **WHEN** `public Failure(string message, Exception inner) : base(message, inner) { }` and
  `new Failure("outer", new InvalidOperationException("inner"))`
- **THEN** its `Message` is `outer` and its `InnerException` is the `InvalidOperationException`, as in .NET

#### Scenario: A typed catch of a derived class

- **WHEN** `class Retry : Failure { public Retry() { Code = 9; } }` is thrown and caught by
  `catch (ArgumentException) { … } catch (Failure f) { return f.Describe() + "|" + (f is Retry); }`
- **THEN** it answers `f9:1|True`, as .NET does

#### Scenario: A constructed generic exception class

- **WHEN** `class Failed<T> : Exception` is thrown as `new Failed<int>(3)` and caught by
  `catch (Failed<string>) { … } catch (Failed<int> f) { return f.Value; }`
- **THEN** the second clause takes it and answers `3`, as .NET does

#### Scenario: The text of the .NET base it calls

- **WHEN** `class Closed : InvalidOperationException { }` and `new Closed().Message`
- **THEN** it is "Operation is not valid due to the current state of the object.", as in .NET

#### Scenario: A parameter's name its .NET base takes

- **WHEN** `class Bad : ArgumentException { public Bad(string name) : base("bad", name) { } }` and
  `new Bad("x")`
- **THEN** its `Message` is "bad (Parameter 'x')" and its `ParamName` is "x", as in .NET

#### Scenario: A member of the class's own under a name the base holds

- **WHEN** `class Lookup : Exception { … public string Name => key; }` and
  `class Renamed : ArgumentException { public Renamed() : base("m", "p") { } public override string ParamName => "q"; }`
- **THEN** `new Lookup("k").Name` is `k`, and `new Renamed()`'s `ParamName` is `q` and its `Message`
  "m (Parameter 'p')", as in .NET, where they read `Lookup` and `p`

#### Scenario: A generic class that throws itself from its constructor

- **WHEN** `class Rethrown<T> : Exception` reads `Message` and throws `this` from its constructor, and
  `new Rethrown<int>(1, true)` is caught by `catch (Rethrown<string>) { … } catch (Rethrown<int> r) { … }`
- **THEN** the second clause takes it, and the message it read is
  "Exception of type 'App.Rethrown`1[System.Int32]' was thrown.", as in .NET, where neither clause took it

### Requirement: An exception type named where a type argument is a type parameter is refused

An exception carries the types it is, its type arguments and those of the types it is nested in among
them, which a typed `catch`, `is` and its name read, and JavaScript erases a type parameter. eqc SHALL
refuse with EQ2014 the construction of an exception type, and a test for one, where a type argument it
carries is, or holds, a type parameter.

#### Scenario: A construction in a generic method

- **WHEN** `static Exception Of<T>() => new Failed<T>();`
- **THEN** the build fails with EQ2014, naming `T`, where the exception carried `T` itself and
  `catch (Failed<int>)` missed what `Of<int>()` threw

#### Scenario: A nested class of a generic class

- **WHEN** `class Cache<T> { public class Missing : Exception { } public void Get() => throw new Missing(); }`
- **THEN** the build fails with EQ2014 at the `new Missing()`

#### Scenario: A test in a generic method

- **WHEN** `catch (Failed<T>)` in `static string Run<T>(Exception e)`
- **THEN** the build fails with EQ2014, where the test compared `T` itself

#### Scenario: Concrete type arguments

- **WHEN** `throw new Failed<int>()` is caught by `catch (Failed<string>)` and `catch (Failed<int>)`
- **THEN** it builds, and the second clause takes it, as in .NET

### Requirement: An argument guard throws as .NET throws it

`ArgumentNullException.ThrowIfNull`, `ArgumentException.ThrowIfNullOrEmpty` and `ThrowIfNullOrWhiteSpace`,
and `ArgumentOutOfRangeException.ThrowIfZero`, `ThrowIfNegative`, `ThrowIfNegativeOrZero`, `ThrowIfEqual`,
`ThrowIfNotEqual`, `ThrowIfGreaterThan`, `ThrowIfGreaterThanOrEqual`, `ThrowIfLessThan` and
`ThrowIfLessThanOrEqual` SHALL throw where .NET throws and pass where .NET passes, with the exception type
.NET throws, its `ParamName`, its `ActualValue` and its message, the values in it written in the current
culture. A parameter's name the call leaves out SHALL be the text of the argument it checks, as
`CallerArgumentExpression` gives it. The arguments SHALL be evaluated once, in the order they are written.
A guard over a type the browser does not hold faithfully, or whose order it cannot reproduce, SHALL be
refused with EQ2004.

#### Scenario: A negative integer

- **WHEN** `int part = -1; ArgumentOutOfRangeException.ThrowIfNegative(part);` runs
- **THEN** it throws an ArgumentOutOfRangeException whose `ParamName` is "part", whose `ActualValue` is -1
  and whose message is "part ('-1') must be a non-negative value. (Parameter 'part')\nActual value was -1.",
  as in .NET, where the build failed with EQ2004

#### Scenario: A real in the current culture

- **WHEN** `ArgumentOutOfRangeException.ThrowIfNegative(-1.5, "v")` runs in pt-BR
- **THEN** its message is "v ('-1,5') must be a non-negative value. (Parameter 'v')\nActual value was -1,5.",
  as in .NET

#### Scenario: A NaN and a negative zero

- **WHEN** `ThrowIfNegative(double.NaN)`, `ThrowIfNegative(-0.0)` and `ThrowIfZero(-0.0)` run
- **THEN** each throws, as in .NET, and `ThrowIfLessThan(-0.0, 0.0)` passes

#### Scenario: Two values compared by the type's own comparer

- **WHEN** `ThrowIfEqual(double.NaN, double.NaN)` and `ThrowIfGreaterThan("b", "a")` run
- **THEN** both throw, as in .NET, and `ThrowIfGreaterThan(double.NaN, double.NaN)` passes

#### Scenario: A null in an equality guard and in an ordering guard

- **WHEN** `string s = null; ArgumentOutOfRangeException.ThrowIfNotEqual(s, "a", "v");` runs
- **THEN** it throws with the message "v ('null') must be equal to 'a'. (Parameter 'v')" and no actual
  value, as in .NET, and `ThrowIfLessThan(s, "a", "v")` throws a NullReferenceException, as .NET's call of
  `CompareTo` through null does

#### Scenario: A string that is empty or white

- **WHEN** `ArgumentException.ThrowIfNullOrWhiteSpace("\u0085", "v")` runs
- **THEN** it throws an ArgumentException with the message "The value cannot be an empty string or
  composed entirely of whitespace. (Parameter 'v')", as in .NET, and `"\u200B"` (a zero-width space), which .NET does not take
  for white space, passes

#### Scenario: A null with no parameter's name

- **WHEN** `ArgumentNullException.ThrowIfNull(null, null)` runs
- **THEN** it throws an ArgumentNullException with the message "Value cannot be null." and no `ParamName`,
  as in .NET

#### Scenario: Arguments named out of order

- **WHEN** `ArgumentOutOfRangeException.ThrowIfGreaterThan(other: Log(1), value: Log(2))` runs
- **THEN** `Log(1)` runs before `Log(2)`, as in .NET

#### Scenario: A type the browser cannot hold

- **WHEN** `ArgumentOutOfRangeException.ThrowIfNegative((Int128)x)` is built
- **THEN** the build fails with EQ2004, naming the type

### Requirement: A member of an exception class with no module fails the build

In a host with no project's compilation, a member an app's exception class declares SHALL fail the build with
EQ2010 where it is reached: such a class has no module there, and is built as the runtime's exception. Its
construction, a `throw`, a typed `catch` and what the runtime's exception carries SHALL build.

#### Scenario: A snippet compiled on its own

- **WHEN** a snippet declares `class Failure : Exception` with a static `Count`, a field `Code` and a method
  `Describe()`, and another class reads `Failure.Count`, `f.Code` or `f.Describe()`
- **THEN** each fails the build with one EQ2010 naming the member, where it failed in the browser

#### Scenario: What the runtime's exception carries

- **WHEN** the same snippet throws `new Failure("m")`, catches it by its type and reads `Message`
- **THEN** it builds

### Requirement: A value the runtime refuses is answered by ActualValue

Where .NET states the actual value in an `ArgumentOutOfRangeException` a framework call throws, the exception the runtime
throws in its place SHALL answer that value from `ActualValue` and SHALL end its message with it, written as the current
culture writes it. Where .NET states none, `ActualValue` SHALL be null and the message SHALL NOT name one. One module of
the runtime SHALL write the actual value into a message, from the value the exception holds. A `float` SHALL be held
with its type. An `int` that is zero SHALL be taken wherever .NET takes a zero, however the browser computed it, and
SHALL be answered as `0` where it is refused.

#### Scenario: A sorted set copied from a negative index

- **WHEN** `new SortedSet<int> { 1 }.CopyTo(new int[1], -1)` runs and the exception is caught
- **THEN** its `ParamName` is `index`, its `ActualValue` is -1 and its message ends with "Actual value was -1.", as in
  .NET, where `ActualValue` was null

#### Scenario: Text joined from past its end

- **WHEN** `string.Join(",", new[] { "a", "b" }, 2, 1)` runs and the exception is caught
- **THEN** its `ParamName` is `startIndex` and its `ActualValue` is 2, as in .NET

#### Scenario: A call .NET states no value for

- **WHEN** `new List<int>(-1)` runs and the exception is caught
- **THEN** its `ActualValue` is null and its message names no actual value, as in .NET

#### Scenario: In a culture with its own minus sign

- **WHEN** a `BoxConstraints` is built with a minimum of -1.5 in sv-SE
- **THEN** the message ends with the value as sv-SE writes it, its minus sign and its decimal comma included

#### Scenario: A float that is not exact in binary

- **WHEN** `new BoxConstraints(-0.1f)` runs, the exception is caught and `$"{e.ActualValue}"` is written
- **THEN** it is `-0.1`, as the message states and as in .NET, where the bare number wrote `-0.10000000149011612`

#### Scenario: A zero that is a quotient

- **WHEN** `int a = 3, b = 4; new StringBuilder("abc").Remove((a - b) / 2, 1)` runs
- **THEN** it removes the first character, as in .NET, though JavaScript answers `-0` for the quotient

#### Scenario: A refused zero that is a quotient

- **WHEN** `int a = -1; new HashSet<int> { 1, 2 }.TrimExcess(a / 2)` runs, the exception is caught and
  `$"{e.ActualValue}"` is written
- **THEN** it is `0`, as the message states and as in .NET, where the quotient itself wrote `-0`

### Requirement: What a range guard refuses is held as an object

The value a range guard of `ArgumentOutOfRangeException` refuses SHALL be held in `ActualValue` as the `object` .NET boxes it to
inside the guard: a `float`, and a nullable one's value, with its type, so its text has a `float`'s digits, a type test answers
for a `float` and a cast gives one back; an enum's member with its type and its name; and a list or an array compared by
reference. A null SHALL stay null. The exception's message SHALL be what it is without it.

#### Scenario: A float

- **WHEN** `ArgumentOutOfRangeException.ThrowIfNegative(-0.1f, "v")` runs and the exception is caught as `e`
- **THEN** `e.ActualValue` is written `-0.1` and `e.ActualValue is float` is true, as in .NET, where they were
  `-0.10000000149011612` and false

#### Scenario: An enum's member

- **WHEN** `ArgumentOutOfRangeException.ThrowIfEqual(Tone.Warm, Tone.Warm, "v")` runs and the exception is caught as `e`
- **THEN** `e.ActualValue` is written `Warm` and equals `Tone.Warm`, as in .NET

#### Scenario: A nullable that is null

- **WHEN** `ThrowIfEqual(n, null, "v")` runs over a `float? n` that is null
- **THEN** `ActualValue` is null, as in .NET
