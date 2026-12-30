## ADDED Requirements

### Requirement: A run of 32-bit operators settles once

An operand of a `uint`'s `&`, `|`, `^`, `>>` or `>>>`, and of a 32-bit `<<`, SHALL cross without the operation that settles it to its
type's width, since the operator reads its low 32 bits, and the result SHALL be settled as before. Of two statements, one after the
other, that assign the same `uint` field, local or parameter, the first SHALL leave the settling to the second where the second is
made of literals, locals and that variable under such operators alone, and where nothing runs to reach the variable: the variable by its
name, or a field of `this` or of a name. An operand of any other operator SHALL be settled, and so
SHALL what a property's setter is handed.

#### Scenario: A generator's steps

- **WHEN** `s ^= s << 13; s ^= s >> 17; s ^= s << 5;` runs forty times over a `uint`
- **THEN** the last statement alone settles `s`, which is what .NET answers

#### Scenario: A generator's step that is divided

- **WHEN** `_seed ^= _seed << 13; _seed = _seed / 2;` runs
- **THEN** the division reads the settled number, as in .NET

#### Scenario: A receiver that runs code

- **WHEN** `Next().Seed = s ^ 1u; Next().Seed = s & 3u;` runs, where `Next` answers another object each time
- **THEN** each object holds its settled number, as in .NET

#### Scenario: A comparison of a run

- **WHEN** `(s | 1) > 5` runs with `s` at 2147483648
- **THEN** it answers true, as in .NET, where a run left unsettled would answer false

### Requirement: An array of numbers checks a position where the write stands

A statement that writes an element of a `T[]` of numbers or booleans at an `int` or a `uint` SHALL check the position in the write
itself, once its value ran, and SHALL call the runtime only to refuse it. What it refuses, when, and what the array then holds SHALL be
what `A write past an array's end is refused` says.

#### Scenario: A sample written in a loop

- **WHEN** `for (var i = 0; i < block.Length; i++) block[i] = Next() * 0.5;` crosses, where `block` is a `double[]`
- **THEN** the loop calls nothing but `Next`, and the array holds what it holds in .NET

#### Scenario: A plain write past the end

- **WHEN** `a[2] = V()` runs over an array of two numbers
- **THEN** `V` ran, `IndexOutOfRangeException` is thrown, and the array has two elements

#### Scenario: An array that is not there

- **WHEN** `a[0] = V()` runs with `a` null
- **THEN** `V` ran and `NullReferenceException` is thrown, with the message .NET gives it
