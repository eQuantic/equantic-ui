## ADDED Requirements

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
