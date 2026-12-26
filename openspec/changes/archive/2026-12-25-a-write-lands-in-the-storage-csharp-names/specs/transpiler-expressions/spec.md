## ADDED Requirements

### Requirement: What names the storage of a write is evaluated once

A write into a member of a mutable value (a struct or a tuple) SHALL evaluate what names the value's storage once, in C#'s
order, and SHALL leave every other name that holds the value as it was, whatever the write is: an assignment, a compound, a step,
a `??=`, a deconstruction, a nested initializer, a key from the end over the value's own indexer, a method that writes the
value, and an `out` or a `ref`. What a call packs into a `params` array SHALL be evaluated element by element, in its turn. A `??=` SHALL evaluate what its target is reached through once,
over a value and over an object.

#### Scenario: An element named by an index that runs code

- **WHEN** `d.Dots[d.Next()].X = 9` runs, where `Next` answers 0 and counts its calls, and `b` was copied from `d.Dots[0]` first
- **THEN** `d.Dots[0].X` is 9, `b.X` is as it was, and `Next` ran once

#### Scenario: A coalescing write

- **WHEN** `a[i++].Name ??= "y"` runs over an array of two objects with no name and `i` at 0
- **THEN** the first object's name is `y`, the second has none, and `i` is 1

### Requirement: The value of a write runs before the storage is given its copy

Where evaluating the value of a write into a member of a mutable value changes the value's storage, or keeps the value it holds,
the write SHALL land in what the storage holds once the value was evaluated, and what was kept SHALL not change with the write.

#### Scenario: A compound whose value writes the same tuple

- **WHEN** `t[0].A += V()` runs, where `V` assigns `t[0].A` and answers `v1`, and `t[0].A` was empty
- **THEN** `t[0].A` is `v1`

#### Scenario: A value that writes a struct held inside the same local

- **WHEN** `p.Last = p.C.Advance()` runs over a local struct `p`, where `Advance` adds one to its own struct and answers it
- **THEN** `p.Last` is 1 and `p.C` moved by one

#### Scenario: A value that holds itself

- **WHEN** `p.Items = [p]` runs over a struct with a list of its own type
- **THEN** the list holds the value as it was before the write, with no list of its own

### Requirement: A write past an array's end is refused

A write to an element of a `T[]` whose position the array has not SHALL throw `IndexOutOfRangeException` and SHALL leave the array
as it was: an assignment, once its value ran, and a compound, a step, a `??=`, an `out`, a `ref`, a write to a member of the
element and a method of it, before anything they evaluate after the element. A deconstruction SHALL check each
element it writes before it evaluates its value, and write nothing, where the element's type is a value's or a sealed one's,
and at the write of that element anywhere else. The same write behind `?.` SHALL answer the same, and a list's behind `?.` SHALL
check the position and move the list's version as a plain one does.

#### Scenario: A compound past the end

- **WHEN** `a[1] += V()` runs over an array of one element
- **THEN** `IndexOutOfRangeException` is thrown, `V` did not run, and the array has one element

#### Scenario: A deconstruction past the end

- **WHEN** `(a[0], a[n]) = (a[n - 1], a[0])` runs over `{ 1, 2 }` with `n` at 2
- **THEN** `IndexOutOfRangeException` is thrown and `a[0]` is 1

#### Scenario: A guarded write in a loop over the list

- **WHEN** `foreach (var x in list) list?[1] = 5` runs over a list of two
- **THEN** the next step of the loop throws `InvalidOperationException`

### Requirement: A method that writes its value runs on storage or on a copy

A method of a mutable value that writes the value's state, a getter among them, SHALL run on what it is called on where that is storage the code may
write (a variable, a `foreach`'s, a `using`'s and one an arm of a `switch` binds among them, a field, an element of an array, what a `ref` refers to), and on a
copy of it anywhere else, a field of a `foreach`'s or a `using`'s variable among them. An iterator
and an async method that write the value SHALL start from a copy of it, whatever they are called on. An operator and a
text C# passes the value to, a record struct's `==` and an interpolation among them, SHALL run on a copy of any value.

#### Scenario: A choice between two variables

- **WHEN** `(c ? a : b).Move(4)` runs, where `Move` adds to the struct's `X`
- **THEN** `a.X` and `b.X` are as they were

#### Scenario: The variable of a loop

- **WHEN** `foreach (var t in tickers) read += t.Next + "|" + t.Next` runs over one struct whose getter adds one to its field and
  answers it
- **THEN** `read` is `1|2`, and the first `Next` of the array's own element answers 1

#### Scenario: A field of a loop's variable

- **WHEN** `foreach (var line in lines) line.From.Move(4)` runs, where `Move` adds to the `X` of the struct in the field
- **THEN** `line.From.X` is as it was

#### Scenario: A getter that counts its reads

- **WHEN** `t.Next` is read twice off a variable another name was copied from, and twice off a property, where the getter adds one
  to the struct's field and answers it
- **THEN** the variable's answer 1 and 2, the other name's first answers 1, and the property's answer 1 and 1

#### Scenario: A variable an arm binds

- **WHEN** `o switch { Dot d => d.Moved(4) + "|" + d.X, _ => "" }` runs over a boxed struct, where `Moved` adds to `X` and
  answers it, from 1
- **THEN** it answers `5|5`, and the boxed struct's `X` is still 1

#### Scenario: A parameter the struct keeps

- **WHEN** `struct Counter(int start)` has a `Next()` that answers `++start`, `b` is a copy of `a`, and `a.Next()` runs
- **THEN** `b.Next()` answers what `a.Next()` did the first time

#### Scenario: An iterator of a struct

- **WHEN** `p.Self().ToList()` runs over a struct whose iterator answers `X`, adds one to it and answers it again, from 1
- **THEN** the list is `1,2` and `p.X` is 1

#### Scenario: A nullable behind a guard

- **WHEN** `d.Maybe?.Plain(3)` runs over a nullable struct whose method adds to its own field and answers it
- **THEN** the answer is the sum, and `d.Maybe` holds what it held

#### Scenario: A field behind a guard

- **WHEN** `d.Root?.D.Move(4)` runs over a field `D` that another name was copied from
- **THEN** `d.Root.D.X` moved by 4 and the other name's did not

## MODIFIED Requirements

### Requirement: A compound assignment behind a null-conditional access computes as one without it

`a?.B op= v` and `a?[i] op= v` SHALL compute what `a.B op= v` and `a[i] op= v` compute over the receiver read once, whatever
the operator, the target's type and what the target is. The types are a type's own operator, a nullable one, a bool, a
fixed-width number, a decimal, an enum, a date and a delegate. The targets are a member of an object, a member of a value a
member holds, a tuple's item, an element of an array, of a rectangular array or of a list, one counted from the end, an entry
of a dictionary or of a type's own indexer, and an event, with accessors or with none, reached through a member or not. A `!`
on the way to the target SHALL change nothing. The receiver and the index SHALL be evaluated once, and nothing after a null
receiver SHALL be.

#### Scenario: A type's own operator behind a null-conditional access

- **WHEN** `h?.M <<= 2` runs over a `Mark` whose `operator <<` adds, and `none?.M <<= 2` over a null receiver
- **THEN** `h.M` is 5 over 3, as in .NET, where the browser stored 0, and the second does nothing

#### Scenario: A number behind a null-conditional access

- **WHEN** `a?[0] += 10` runs over a `byte[]` that holds 250, and `b?[0] /= 2` over an `int[]` that holds 5
- **THEN** they hold 4 and 2, as in .NET, where the browser held 260 and 2.5

#### Scenario: An entry behind a null-conditional access

- **WHEN** `m?["k"] += 5` runs over a dictionary that holds 1 under `k`, and `a?[^1] += 5` over an array that ends in 3
- **THEN** the entry holds 6 and the last element 8, as in .NET, where the build refused both

#### Scenario: A member of a value behind a null-conditional access

- **WHEN** `r?.M.V <<= 2` runs over a field `M` that holds a struct another name was copied from
- **THEN** `r.M.V` is written and the other name's value is as it was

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
another value whole. An element of an array SHALL be held whatever names it, since its position is checked before the call.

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

- **WHEN** `Swap(ref i, ref j)` runs over locals no other code writes
- **THEN** the call is written with those names alone, and holds nothing before it

#### Scenario: An element past the array's end

- **WHEN** `Swap(ref cells[3], ref cells[0])` runs over an array of three
- **THEN** `IndexOutOfRangeException` is thrown and `Swap` does not run
