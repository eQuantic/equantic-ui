## ADDED Requirements

### Requirement: What a switch and a foreach go over is outside what they declare

What a `switch` statement reads SHALL be evaluated once, before anything its block declares is in scope, and what a `foreach`
goes over before its item is. A name either declares SHALL hide nothing from it.

#### Scenario: A switch whose block declares the name it reads

- **WHEN** `switch (a) { case 1: int a = 0; return a; default: a = 2; return a; }` runs in a local function, over an outer `a` of 1
- **THEN** it reads the outer `a` and answers 0, where the browser threw a ReferenceError

#### Scenario: A foreach whose item has the name of what it goes over

- **WHEN** `foreach (var a in a) sum += a;` runs in a local function, over an outer `a` that holds 1 and 2
- **THEN** `sum` is 3, where the browser threw a ReferenceError
