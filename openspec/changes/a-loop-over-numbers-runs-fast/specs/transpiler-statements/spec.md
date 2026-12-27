## ADDED Requirements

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
