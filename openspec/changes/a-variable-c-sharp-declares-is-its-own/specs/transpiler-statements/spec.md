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

### Requirement: Every variable of a using is held for the ones after it

Each variable a `using` statement or declaration names SHALL be declared, and held inside the `try` of the one before it. They SHALL be
disposed from the last to the first. One that throws where it is made SHALL leave the ones before it disposed, and one that throws where
it is disposed SHALL leave none of the others held.

#### Scenario: Two variables of one statement

- **WHEN** `using (Lease a = new(1), b = new(3)) { log += a.N + b.N; }` runs, where `Dispose` adds `d` and its `N`
- **THEN** the log reads `4d3d1`, as in .NET, where the browser threw on the name `b`

#### Scenario: One that throws where it is made

- **WHEN** `using Lease a = new(1), b = new(2);` runs, where the constructor throws for 2
- **THEN** `a` is disposed and the exception reaches the caller, as in .NET

### Requirement: A local function reads what a using holds and what follows it

A local function SHALL read and write every variable of the block that declares it: each resource a `using` declaration of the block names,
what a resource's value declares, and every variable after it, whether the function names it or calls another local function that does.

#### Scenario: The second resource

- **WHEN** `using Lease a = new(1), b = new(3); return Go(); int Go() => b.N;` runs
- **THEN** it answers 3, as in .NET

#### Scenario: Through another function

- **WHEN** `using Lease a = new(1), b = new(3); return Go(); int Go() => Deep() + 1; int Deep() => b.N;` runs
- **THEN** it answers 4, as in .NET
