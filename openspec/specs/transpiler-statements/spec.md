# transpiler-statements Specification

## Purpose
How a statement's own semantics cross to the browser where JavaScript's statement of the same name
means something else: a lock's expression, a for loop's variable, a delegate called as a value.

## Requirements

### Requirement: A lock runs its expression

A `lock` statement SHALL evaluate its expression once, before its body, unless the expression only
reads a local, a parameter, a field or `this`.

#### Scenario: A gate made by a call

- **WHEN** browser-side code locks on `Gate()`, which counts its calls
- **THEN** `Gate` has been called once when the body runs, as in .NET

### Requirement: A for loop's variable is one per loop

A variable a `for` statement declares SHALL be one variable for the whole loop, so a closure created
in any iteration reads its current value, as .NET's does. A variable its initializer declares (`out
var n`) SHALL be one for the whole loop too, declared before the code that assigns it.

#### Scenario: Three closures

- **WHEN** a loop over `i` from 0 to 2 adds `() => i` to a list, and the three are called after it
- **THEN** they answer `3`, `3` and `3`, as in .NET

#### Scenario: An initializer's out variable

- **WHEN** a loop is written `for (int i = Seed(out var n); i < n; i++)`, `Seed` setting `n` to `2`,
  and adds `() => i * 10 + n` to a list
- **THEN** the two closures answer `22` each, as in .NET

### Requirement: A delegate value is called as the value its expression gives

A delegate invoked through any expression but a bare name (`fs[0]()`, `Make()()`, `box.Done()`, `pair.Item1()`) SHALL call
the value the expression gives. One a member holds SHALL be read as that member is, a tuple's item included, by its name
and by `ItemN`.

#### Scenario: A delegate from a list

- **WHEN** browser-side code calls `ops[1](ops[0](3))` over a local array of two lambdas
- **THEN** it answers what .NET answers

#### Scenario: A delegate in a tuple's item

- **WHEN** browser-side code calls `t.F(4)` and `t.Item1(4)` over `(Func<int, int> F, int N) t`
- **THEN** both answer what .NET answers, where the call was `t.f(4)` over an array and threw

### Requirement: A new object is a value of its own

`new object()` SHALL be a fresh value equal only to itself.

#### Scenario: Two objects

- **WHEN** browser-side code compares two `new object()` with `==`
- **THEN** the answer is `false`, as in .NET

### Requirement: A local function's out parameter reaches its caller

A local function with an `out` or `ref` parameter SHALL take the variable its caller hands it, as a method's
and a lambda's do, and answer its own value.

#### Scenario: A measuring helper

- **WHEN** a local function `int Measure(string s, out int length)` sets `length = s.Length` and is
  called as `Measure("abc", out var n)`
- **THEN** `n` is `3`, as in .NET

### Requirement: A declared variable keeps the type C# declared

A variable a local declaration or a `for` head declares SHALL be written with the type C# declared wherever TypeScript would infer a narrower one from its initializer: a type C# declared nullable, a `this` initializer, which TypeScript types as the class's polymorphic `this`, and a wider declared type.

#### Scenario: A for head that walks up from this

- **WHEN** a method declares `for (EmittedChain? at = this; at != null; at = at.Parent) depth++;`
- **THEN** the twin writes `for (let at: EmittedChain | null = this; …)`, and the runtime's `tsc` accepts it, where `let at = this` fails with TS2322

### Requirement: A using with no declaration writes the same module on every compile

A `using` whose resource is an expression and no declaration, `using (Open())`, SHALL hold the resource under one
fixed name the C# source cannot spell, in the block its lowering opens, so the same C# SHALL write the same module on
every compile, and a nested one SHALL hold and dispose its own.

#### Scenario: Two compiles of one using

- **WHEN** the same `using ((IDisposable?)null) { … }` is compiled twice
- **THEN** both write the same module, holding the resource as `const $disposable`; a name drawn from a fresh `Guid`
  wrote another one each time

#### Scenario: Two nested resources with no name

- **WHEN** `using (new Res(log, "a")) using (new Res(log, "b")) { log.Add("body"); }` runs
- **THEN** the log reads `body,b,a`, as in .NET

### Requirement: A local inferred from this is its class

A local whose type C# infers from `this` SHALL cross typed as the class, by the name its twin has, and SHALL let null
through only where a value assigned to it later may be null by C#'s flow state.

#### Scenario: A walk to null

- **WHEN** `var n = this` is walked with `n = n.Next`, where `Next` is nullable
- **THEN** the twin declares `let n: Node | null = this`, and the runtime's `tsc` reads it without TS2322

#### Scenario: A sibling assigned

- **WHEN** `var best = this` is later assigned another instance
- **THEN** the twin declares `let best: Node = this`

#### Scenario: A closure that reads it

- **WHEN** `var self = this` is only read, by a lambda
- **THEN** the twin declares `let self: Node = this`, so the lambda reads an instance

### Requirement: A body that yields answers its sequence, whatever declares it

A method, an accessor, an operator or a local function whose own body yields SHALL answer the sequence its yields make,
in order, up to its end or its `yield break`. The body SHALL run when it is called, not as its sequence is read. What a
lambda or a local function inside it yields or returns SHALL be that function's, and the outer body SHALL go on filling
its own sequence after it. A variable of the app's own SHALL keep its value whatever it is named: a parameter of the
function, read or not, one it captures, and the variable of a loop, whether or not the loop converts its element. A body
that yields and holds a loop that runs and never ends SHALL be refused with EQ2005, whatever declares it and whether or not
that loop is the one that yields, and C#'s own flow graph SHALL say whether one does: a `break` leaves the loop it is written
in or the one its label names, a condition whose operands are constants, a pattern's and a `case`'s included, has the answer
they give, and what that answer keeps from running leaves nothing. A loop that throws, by a statement, by an expression or in
a `finally`, SHALL end unless a `catch` inside it is sure to take what it throws: one with no filter, of its type or of a base
of it. A throw the loop runs once, in what a `for` starts from, ends nothing, and neither does the arm that closes a `switch`
expression by taking every value, `_ => throw …`, `var other => throw …` or, over an `int`, `int other => throw …`, which says
that no value is left. An arm that takes all but a null, `{ } other => throw …` over a `string`, is a way out. A method the
loop calls is not read: one that only ends by what that method throws is refused, unless a `catch` around the call leaves the
loop, whether it is written inside the loop or around it. A loop with a `catch` around it that calls nothing, and runs nothing
else that can throw, is not left by it. A body the compiler has no model of is not asked.

#### Scenario: A local function that yields

- **WHEN** `var most = 3; IEnumerable<int> Upto(int n) { for (var i = 0; ; i++) { if (i > n || i == most) yield break; yield return i; } }`
  is read as `string.Join(",", Upto(10))`
- **THEN** it answers `0,1,2`, as .NET does, where the module did not load

#### Scenario: One iterator inside another

- **WHEN** `IEnumerable<int> Outer() { yield return 1; IEnumerable<int> Inner() { yield return 2; yield return 3; } foreach (var x in Inner()) yield return x * 10; yield return 4; }`
  is read as `string.Join(",", Outer())`
- **THEN** it answers `1,20,30,4`, as .NET does

#### Scenario: A loop inside it that converts its element

- **WHEN** `public IEnumerable<long> Of(int[] xs) { foreach (long seq in xs) yield return seq; }` is read as
  `string.Join(",", Of(new[] { 1, 2 }))`
- **THEN** it answers `1,2`, as .NET does

#### Scenario: An operator that yields

- **WHEN** `public record Pair(int A, int B)` declares
  `public static IEnumerable<int> operator *(Pair p, int times) { for (var i = 0; i < times; i++) { yield return p.A; yield return p.B; } }`
  and `string.Join(",", new Pair(1, 2) * 2)` runs
- **THEN** it answers `1,2,1,2`, as .NET does

#### Scenario: A variable named `_seq`

- **WHEN** `IEnumerable<int> Parts(int _seq) { yield return 1; yield return _seq; }` is read as `string.Join(",", Parts(7))`
- **THEN** it answers `1,7`, as .NET does

#### Scenario: A parameter the body never reads

- **WHEN** `IEnumerable<int> Of(int seq) { yield return 1; yield return 2; }` is read as `string.Join(",", Of(7))`
- **THEN** it answers `1,2`, as .NET does, where the module did not load

#### Scenario: A local function that never ends

- **WHEN** `IEnumerable<int> Naturals() { var i = 0; while (true) yield return i++; }` is declared inside a method
- **THEN** the build refuses it with EQ2005

#### Scenario: A loop left by its label, or by a throw

- **WHEN** `outer: while (true) { for (var i = 0; ; i++) { if (i == 2) break outer; yield return i; } }` is an iterator's body, or
  `while (true) yield return xs[i++] ?? throw new InvalidOperationException();`
- **THEN** each builds, and answers `0,1` and .NET's exception

#### Scenario: A break that is another loop's

- **WHEN** an iterator's body is `while (true) { foreach (var (a, b) in pairs) { if (a == 1) break; } yield return 1; }`
- **THEN** the build refuses it with EQ2005, where it built and the tab hung

#### Scenario: A throw a catch may not take

- **WHEN** an iterator's body is `while (true) { try { if (i == 2) throw new InvalidOperationException("done"); } catch (FormatException) { } yield return i++; }`
- **THEN** it builds, and the browser answers .NET's exception

#### Scenario: A loop that ends by what a method throws, inside a `try`

- **WHEN** an iterator's body is
  `try { while (true) read.Add(left.Dequeue()); } catch (InvalidOperationException) { } foreach (var x in read) yield return x;`
- **THEN** it builds and answers what the queue held, as .NET does, while `try { while (true) i++; } catch (Exception) { }` in its
  place is refused with EQ2005

#### Scenario: A throw in a `finally`

- **WHEN** an iterator's body is
  `while (true) { try { yield return n; } finally { if (n++ > 2) throw new InvalidOperationException("done"); } }`
- **THEN** it builds, and the browser answers .NET's exception

#### Scenario: An iterator declared inside a `try` or a `foreach` of the method around it

- **WHEN** `foreach (var x in xs) { IEnumerable<int> Twice() { yield return x; yield return x; } total += Twice().Sum(); }` runs
- **THEN** it builds and answers as .NET does, since what is around the method's code is not the iterator's

#### Scenario: A switch expression that names every value

- **WHEN** an iterator's body is `while (true) yield return (i++ % 2) switch { 0 => "a", 1 => "b", _ => throw new InvalidOperationException() };`
- **THEN** the build refuses it with EQ2005, since the arm that never runs ends nothing

### Requirement: A using disposes the value it holds

The variable a `using` declares, and the one it holds an expression under, SHALL hold a value of its own. A `Dispose` that writes the value it
is called on SHALL write that one alone: not the variable, the field, the element, the parameter or the boxed value the `using` was given,
nor what its body copied from the variable.

#### Scenario: A struct whose Dispose writes it

- **WHEN** `var kept = new Guard { N = 1 }; using (var g = kept) { } return kept.N;` runs, where `Guard.Dispose` sets `N` to 9
- **THEN** it answers 1, as in .NET, where the browser answered 9, and so do `using (kept)`, `using var g = kept;`, a field and a list's item

#### Scenario: What the body took from the variable

- **WHEN** `using (var g = new Guard { N = 1 }) { list.Add(g); }` runs
- **THEN** `list[0].N` is 1

#### Scenario: A resource a later one is made by writing

- **WHEN** `using (Turn a = new Turn { N = 1 }, b = a.Next()) { log += a.N; }` runs, where `Next` adds one to `N` and `Dispose` writes nothing
- **THEN** the log starts with 2, as in .NET, where the browser threw on an assignment to a constant

### Requirement: Every variable of a using is held for the ones after it

Each variable a `using` statement or declaration names SHALL be declared, and held inside the `try` of the one before it. They SHALL be
disposed from the last to the first. One that throws where it is made SHALL leave the ones before it disposed, and one that throws where
it is disposed SHALL leave none of the others held. So SHALL a declaration behind a label be held, and refused where its `Dispose` stays on
the server.

#### Scenario: Two variables of one statement

- **WHEN** `using (Lease a = new(1), b = new(3)) { log += a.N + b.N; }` runs, where `Dispose` adds `d` and its `N`
- **THEN** the log reads `4d3d1`, as in .NET, where the browser threw on the name `b`

#### Scenario: One that throws where it is made

- **WHEN** `using Lease a = new(1), b = new(2);` runs, where the constructor throws for 2
- **THEN** `a` is disposed and the exception reaches the caller, as in .NET

### Requirement: A local function reads what a using holds and what follows it

A local function SHALL read and write every variable of the block that declares it: each resource a `using` declaration of the block names,
what a resource's value declares, and every variable after it, whether the function names it or calls another local function that does, in
the block of a lambda after a `?.` and of a query's as in any other. A constant it reads and a variable it writes SHALL be there wherever
C# calls the function from, or takes it as a value, ahead of the line that declares them included.

#### Scenario: The second resource

- **WHEN** `using Lease a = new(1), b = new(3); return Go(); int Go() => b.N;` runs
- **THEN** it answers 3, as in .NET

#### Scenario: Through another function

- **WHEN** `using Lease a = new(1), b = new(3); return Go(); int Go() => Deep() + 1; int Deep() => b.N;` runs
- **THEN** it answers 4, as in .NET

#### Scenario: A lambda after a null check

- **WHEN** `items?.Select(x => { using Lease a = new(x), b = new(x + 1); return Go(); int Go() => a.N * 10 + b.N; }).Sum()` runs over 3 and 4
- **THEN** it answers 79, as in .NET

#### Scenario: A constant declared after the call

- **WHEN** `var early = Go(false); using Lease a = new(1); const int K = 3; return early + Go(true); int Go(bool deep) => deep ? K : 0;` runs
- **THEN** it answers 3, as in .NET, and so does a block with no `using`, where the browser threw on `K`

#### Scenario: A variable declared after the call that writes it

- **WHEN** `Set(); using Lease a = new(1); int n = 1; Set(); return n + a.N; void Set() => n = 5;` runs
- **THEN** it answers 6, as in .NET, and so does a block with no `using`, a delegate of `Set` taken first, and an `n` that an `out var`, a
  deconstruction or a pattern declares, where the browser threw on `n`

### Requirement: What a label stands in front of is its block's

A label SHALL be written where a `break` or a `continue` can name it, which is in front of a loop or a `switch`. In front of any other
statement it SHALL be left out, and what the statement declares, a variable, a constant, a local function, a resource or what a call hands
back, SHALL be the block's.

#### Scenario: A using declaration behind a label

- **WHEN** `open: using var a = new Lease(1); log += a.N;` runs, where `Dispose` adds `d` and its `N`
- **THEN** the log reads `1d1`, as in .NET, where nothing disposed it

#### Scenario: A variable a call declares behind a label

- **WHEN** `start: Lease.Of(1, out var next); return next;` runs
- **THEN** it answers what .NET answers, where the browser threw on the name `next`

### Requirement: What a statement reads twice is kept without a function

Where an expression stands as a statement of its own and the JavaScript it crosses as names a part of it more than once, the twin
SHALL evaluate that part once, in C#'s order, into a constant of a block around the statement, and SHALL make no function for it. An
expression whose value is read SHALL keep the function, which is an expression too. A statement that awaits SHALL await in the
function it is in.

#### Scenario: An element of a field's array in a loop

- **WHEN** `for (var c = 0; c < 2; c++) _last[c] += v;` crosses, where `_last` is a field
- **THEN** the loop's body makes no function, and the array holds what it holds in .NET

#### Scenario: A value that replaces the array

- **WHEN** `_last[0] += Swap()[1]` runs, where `Swap` gives `_last` another array
- **THEN** the element written is the first array's, as in .NET

#### Scenario: A receiver and a position that run code

- **WHEN** `Swap()[Next()] += 3` runs
- **THEN** `Swap` and `Next` each ran once, in that order
