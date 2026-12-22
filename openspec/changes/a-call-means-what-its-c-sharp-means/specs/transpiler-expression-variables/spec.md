## ADDED Requirements

### Requirement: What one section of a switch declares is every section's

A local, a constant, the names of a `var (a, b)` and a local function that a section of a `switch` statement declares SHALL
be the whole block's: another section SHALL be able to assign and read the local, read the constant whether or not the
section that declares it ran, and call the function, before its declaration too. Each run of the switch SHALL have its own.
A local only its own section names SHALL be declared where it is written. What the switch reads SHALL be evaluated once,
before anything its block declares is in scope.

#### Scenario: A local another section assigns

- **WHEN** `switch (k) { case 1: int a = 1; return a; default: a = 2; return a; }` runs with `k` 2
- **THEN** it answers 2, as in .NET, where the browser threw a ReferenceError

#### Scenario: A constant of a section that did not run

- **WHEN** `switch (k) { case 1: const int Step = 4; return Step; default: return Step + 1; }` runs with `k` 2
- **THEN** it answers 5

#### Scenario: A lambda in a loop

- **WHEN** a switch in a loop's body declares `n` in one section and assigns it in another, and each adds `() => n` to a list
- **THEN** each lambda answers the value of its own turn

#### Scenario: What the switch reads has the name of a local of its block

- **WHEN** `switch (a) { case 1: int a = 0; return a; default: a = 2; return a; }` runs in a local function, over an outer `a` of 1
- **THEN** it reads the outer `a` and answers 0, where the browser threw a ReferenceError

#### Scenario: Over patterns

- **WHEN** the sections test patterns, and one calls a local function another declares
- **THEN** it runs, as in .NET
