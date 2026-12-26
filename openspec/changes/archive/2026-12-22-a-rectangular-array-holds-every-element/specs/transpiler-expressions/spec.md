# transpiler-expressions

## ADDED Requirements

### Requirement: A rectangular array holds every element

A rectangular array, `T[,]` and every higher rank, SHALL hold one element for each place its dimensions name. Created by
its sizes, each element SHALL be its type's default, a struct's each its own. Created by its values, each SHALL be the
value written at its place, and a size written beside them SHALL be its dimension's length where no row says it. Every form C# reads or writes an element by SHALL reach that element alone, its receiver and
its indexes evaluated once: a read, an assignment, a compound one, a step, `??=`, `?[…]`, a deconstruction's target, and
a `ref` or an `out` argument. An index outside its own dimension SHALL throw `IndexOutOfRangeException`, and a negative
size `OverflowException`, in .NET's words.

#### Scenario: Created by its sizes, then written

- **WHEN** `var g = new int[2, 3]; g[1, 2] = 5; return g[1, 2] + "|" + g[0, 2];`
- **THEN** it answers `5|0`, as .NET does, where the write threw

#### Scenario: A size beside no row

- **WHEN** `var g = new int[0, 3] { }; return g.GetLength(0) + "|" + g.GetLength(1);`
- **THEN** it answers `0|3`, as .NET does

#### Scenario: An array of structs

- **WHEN** `var g = new Dot[2, 2]; g[0, 0].X = 4; return g[0, 0].X + "|" + g[0, 1].X;` over a struct `Dot`
- **THEN** it answers `4|0`

#### Scenario: Indexes that run code

- **WHEN** `g[Next(), Next()] += 10` over `{ { 1, 2, 3 }, { 4, 5, 6 } }`, `Next` answering 0 and then 1
- **THEN** `g[0, 1]` is 12, and `Next` ran twice

#### Scenario: An element handed by reference

- **WHEN** `int.TryParse("12", out g[0, 1])` and `Swap(ref g[0, 0], ref g[0, 1])`
- **THEN** each writes the element it names

#### Scenario: A column past its row

- **WHEN** `g[0, 3]` of a `new int[2, 3]`
- **THEN** it throws `IndexOutOfRangeException`, where a flat position alone would answer the next row's first element

### Requirement: A type test of a rectangular array asks what the value is held as

A type test of an array of more than one dimension, by `is`, `as`, a pattern or `OfType`, SHALL answer whether the value is
null where the type it is held as is that array's, or one C# converts to it by reference (`string[,]` asked for
`object[,]`), and SHALL never ask for a JavaScript array, which the runtime's class is not. Over any other value it SHALL
fail the build with EQ2004 naming the type, as a test of an array of one dimension does over a value that does not say what
its elements are.

#### Scenario: A member that may be null

- **WHEN** `Late is int[,] grid` over a member `int[,]? Late` that holds `{ { 1, 2 } }`
- **THEN** it is true and `grid[0, 1]` is 2, and it is false while the member holds null

#### Scenario: A test over an object

- **WHEN** a component writes `o is int[,]` or `o as int[,]` of an `object`
- **THEN** the build fails with EQ2004 naming the type and saying why no test can tell it, where the refusal named a package

## MODIFIED Requirements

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
- **THEN** the last element of the new array is written, as in .NET, since the element is taken after `Swap` ran; the
  build refused it

### Requirement: A ref or out argument's element is taken once

A place passed as a `ref`, an `out` or an `in` argument, an element of an array of any rank, a field or an item of a
tuple, with a `!` after it or none, SHALL have its receiver and its position evaluated once, where the argument is written, and the call SHALL read it and the write-back
write it through that one receiver and position, whatever the method, another argument or a function it reaches does to
the names the place is written with. What the call evaluates before it, the receiver, the delegate it calls and the
arguments written ahead of it, SHALL be evaluated before it where one of them runs code or reads what a later one changes, and an argument written
after a reference that could change what it refers to SHALL be evaluated before the value is read. A place whose names
nothing can move SHALL be named again: a local or a parameter that no other argument and no lambda, local function or
query writes, `this`, a constant, and a readonly field of a class or of a readonly struct outside the constructor that
sets it. A readonly field of another struct SHALL be taken once like any other place, since a method can give `this`
another value whole.

#### Scenario: A ref element counted from the end

- **WHEN** `Twice(ref Get()[^1])` runs over `{ 1, 2 }`, `Twice` doubling its parameter
- **THEN** the array holds `1,4` and `Get` ran once, as in .NET; it ran twice

#### Scenario: A ref element whose position steps

- **WHEN** `Twice(ref a[i++])` runs over `{ 1, 2, 3 }` with `i` at 0
- **THEN** the array holds `2,2,3` and `i` is 1, as in .NET

#### Scenario: Two ref elements of calls

- **WHEN** `Swap(ref Get()[^1], ref Get()[0])` runs over `{ 1, 2, 3 }`
- **THEN** the array holds `3,2,1` and `Get` ran twice, in order, as in .NET

#### Scenario: A method that moves the index

- **WHEN** `Step(ref Line[N])` runs with `N` at 0, `Step` raising `N` and adding 5 to its parameter
- **THEN** `Line[0]` is 5, as in .NET; the call wrote `Line[1]`

#### Scenario: A method that replaces the object

- **WHEN** `Replace(ref Cell.V)` runs, `Replace` assigning another object to `Cell`
- **THEN** the object the call named is written, as in .NET; the new one was

#### Scenario: A call written before the place

- **WHEN** `Add(Next(), ref Line[N])` runs, `Next` raising `N`
- **THEN** the element at the raised `N` is written, as in .NET, and the same of `Put(Next(), out a[^1])` and of
  `Take(i, ref g[0, i--])` over a rectangular array, which failed the build with EQ1004

#### Scenario: A delegate an argument replaces

- **WHEN** `step(Next(), ref a[i])` runs, `Next` assigning another delegate to `step` and raising `i`
- **THEN** the delegate `step` held before `Next` ran is called, as in .NET, and the same of a delegate in a field or a
  property

#### Scenario: An item of a tuple

- **WHEN** `Step(ref Pairs[N].A)` runs with `N` at 0 over an array of `(int A, int B)`, `Step` raising `N`
- **THEN** the item of `Pairs[0]` is written, as in .NET; the one of `Pairs[1]` was

#### Scenario: An element said not to be null

- **WHEN** `named.TryGetValue("a", out names[0, 1]!)` runs over a `string[,]`
- **THEN** the element is written, as it is without the `!`

#### Scenario: A call written after a reference

- **WHEN** `AddTo(ref Line[1], Bump())` runs, `Bump` writing `Line[1]`
- **THEN** the method reads the value `Bump` wrote, as in .NET; it read the one before

#### Scenario: A place nothing moves

- **WHEN** `Swap(ref cells[i], ref cells[j])` runs over locals no other code writes
- **THEN** the call is written with those names alone, and holds nothing before it
