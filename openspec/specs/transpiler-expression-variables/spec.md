# transpiler-expression-variables Specification

## Purpose
Where the JavaScript declares a variable a C# expression declares (a pattern's binding, an `out var`,
a deconstruction's element), with the scope C# gives it. The name it is declared under is the one
`transpiler-names` gives every reader.

## Requirements

### Requirement: An expression variable is declared by its statement, with C#'s scope

A variable a C# expression declares SHALL be declared by the JavaScript the statement holding it is
written as, with the scope Roslyn gives it. An expression statement, an `if`, a `return`, a `throw`,
a `yield return`, a local declaration, a `switch`'s governing expression and a `lock` SHALL declare
it in the block it lives on in, where the statements after them can read it; when that block is a
switch's, every section SHALL be able to assign and read it. A `while`, a `do`, a `for`, a
`foreach` and a `using` SHALL declare it inside the statement, so two sibling statements may bind
one name. A variable a lambda, an anonymous method, a local function or a query clause declares
SHALL be declared inside it, once for every call.
In TypeScript an `out var` of a named type SHALL be declared by that type, definitely assigned, and a miss
that leaves null there SHALL write it as one TypeScript takes, so a value read through it stays typed. It SHALL
admit a null when its parameter is declared nullable or when its declaration writes a nullable type. It SHALL be
so in every scope that declares one: a statement's block, a `while`'s, a `do`'s and a `for`'s head, where a
definite assignment is no part of the grammar and the variable starts as `undefined!`, a `using`'s resource, a
`catch` filter, a switch's sections and guards, a switch expression's arms, an initializer and a constructor's base
call. A method's own `out` parameter SHALL be a reference typed by its variable's type.
Where one declaration holds a name that separate C# scopes declare (two arms, two filters, two guards), the name SHALL
be typed only when every declaration of it there is an `out var` of that one type, and SHALL stay `any` otherwise.

#### Scenario: The guard idiom reads it after the if

- **WHEN** `if (!int.TryParse("7", out var r)) return -1; return r;` runs
- **THEN** it answers 7

#### Scenario: A deconstruction's elements

- **WHEN** `(var c, var d) = (3, 4); return c + d;` and `var (a, (b, c)) = (1, (2, 3)); return a * 100 + b * 10 + c;` run
- **THEN** they answer 7 and 123

#### Scenario: A switch section assigns what another declared

- **WHEN** `switch (k) { case 1: int.TryParse("5", out var a); return a; case 2: a = 7; return a; default: return 0; }` runs with `k` 2
- **THEN** it answers 7

#### Scenario: A variable named like the switch's subject used to be

- **WHEN** `return 1 switch { 1 => int.TryParse("2", out var _s) ? _s : 0, _ => 0 };` runs
- **THEN** it answers 2, the switch binding its subject to a name no C# identifier holds

#### Scenario: Two sibling loops bind one name

- **WHEN** two consecutive `while` loops each declare `out var n` in their condition, adding 1 twice and then 2 three times
- **THEN** the total is 8

#### Scenario: A recursive local function has its own variable on every call

- **WHEN** `int Digits(int depth) { int.TryParse(depth.ToString(), out var d); var rest = depth > 0 ? Digits(depth - 1) : 0; return d * 10 + rest; }` answers `Digits(2)`
- **THEN** it answers 30

#### Scenario: A list read through an out var is walked typed

- **WHEN** a method reads `TryGetValue(pointer, out var arena)` on a `Dictionary<int, Pointer>` and walks
  `foreach (var member in arena.Members)` over a `List<string>`
- **THEN** the module declares `let arena!: Pointer;`, a miss writes `arena = null!`, and the runtime's `tsc` takes
  the walk, whose elements are strings

#### Scenario: An out var declared nullable

- **WHEN** a method reads `TryGetValue(pointer, out Pointer? seen)` on a `Dictionary<int, Pointer>` and later writes
  `seen = null`
- **THEN** the module declares `let seen!: Pointer | null;`, and the runtime's `tsc` takes the write

#### Scenario: An out var in every scope

- **WHEN** a class reads `Pointers.TryGetValue(id, out var next)` on a `Dictionary<int, Pointer>` in a `while`'s, a
  `do`'s and a `for`'s condition, in a `using`'s resource, a `catch` filter, a switch's section and its guard, a
  switch expression's arm, a field's initializer and a constructor's base call, and walks `next.Members` where the
  scope allows it, and a method assigns its own `out Pointer held` and walks `held.Members`
- **THEN** each is declared `Pointer` (a loop's head `next: Pointer = undefined!`), and the runtime's `tsc` takes
  every walk; declared `any`, it refused them with TS18046

#### Scenario: One name declared with two types

- **WHEN** two arms of a switch expression, two `catch` filters, or a guard and another section's pattern each
  declare `found`, one as a `Pointer` and the other as a `List<string>` or a `string`
- **THEN** the declaration they share is `found: any`, and the runtime's `tsc` takes both assignments; typed by the
  first, it refused the second with TS2322

### Requirement: A loop's condition has a fresh variable every time round

A variable declared in a `while`'s, a `do`'s or a `for`'s condition, and in a `foreach`'s body,
SHALL be a new variable on every iteration, as .NET makes it: a closure made in one iteration SHALL
keep that iteration's value.

#### Scenario: A closure over a while's condition

- **WHEN** a `while (int.TryParse(i < 2 ? (i + 1).ToString() : "x", out var n))` loop adds `() => n` to a list on each iteration, and the first two closures answer `a() * 10 + b()`
- **THEN** it answers 12

#### Scenario: A closure over a foreach body's out var

- **WHEN** a `foreach` over `"1"` and `"2"` parses each into `out var n` and adds `() => n`, and the closures answer `a() * 10 + b()`
- **THEN** it answers 12

### Requirement: Every member kind declares what its expressions declare

A getter, a setter, a constructor, a method and its local functions, an iterator, a field's and a
property's initializer, a record's methods, accessors, operators and conversions, and a component's
Build SHALL each declare the variables their expressions declare, in the TypeScript eqc emits and
in plain JavaScript. Two initializers of one class MAY bind the same name. Plain JavaScript SHALL
carry no type annotation on a declaration.

#### Scenario: Two field initializers binding one name

- **WHEN** a class declares `_first = int.TryParse("9", out var parsed) ? parsed : 0` and `_second = int.TryParse("8", out var parsed) ? parsed : 0`, and a property answers `_first * 10 + _second`
- **THEN** the property answers 98, in both of the emitter's modes

#### Scenario: A component's Build

- **WHEN** a component's Build runs `int.TryParse("7", out var number); (var tens, var units) = (3, 4);` and stores `number * 100 + tens * 10 + units`
- **THEN** it stores 734

### Requirement: What a switch and a foreach go over is outside what they declare

What a `switch` statement reads SHALL be evaluated once, before anything its block declares is in scope, and what a `foreach`
goes over before its item is. A name either declares SHALL hide nothing from it.

#### Scenario: A switch whose block declares the name it reads

- **WHEN** `switch (a) { case 1: int a = 0; return a; default: a = 2; return a; }` runs in a local function, over an outer `a` of 1
- **THEN** it reads the outer `a` and answers 0, where the browser threw a ReferenceError

#### Scenario: A foreach whose item has the name of what it goes over

- **WHEN** `foreach (var a in a) sum += a;` runs in a local function, over an outer `a` that holds 1 and 2
- **THEN** `sum` is 3, where the browser threw a ReferenceError
