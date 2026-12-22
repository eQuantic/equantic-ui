# transpiler-expressions

## ADDED Requirements

### Requirement: A rectangular array holds every element

A rectangular array, `T[,]` and every higher rank, SHALL hold one element for each place its dimensions name. Created by
its sizes, each element SHALL be its type's default, a struct's each its own. Created by its values, each SHALL be the
value written at its place. Every form C# reads or writes an element by SHALL reach that element alone, its receiver and
its indexes evaluated once: a read, an assignment, a compound one, a step, `??=`, `?[…]`, a deconstruction's target, and
a `ref` or an `out` argument. An index outside its own dimension SHALL throw `IndexOutOfRangeException`, and a negative
size `OverflowException`, in .NET's words.

#### Scenario: Created by its sizes, then written

- **WHEN** `var g = new int[2, 3]; g[1, 2] = 5; return g[1, 2] + "|" + g[0, 2];`
- **THEN** it answers `5|0`, as .NET does, where the write threw

#### Scenario: An array of structs

- **WHEN** `var g = new Dot[2, 2]; g[0, 0].X = 4; return g[0, 0].X + "|" + g[0, 1].X;` over a struct `Dot`
- **THEN** it answers `4|0`

#### Scenario: Indexes that run code

- **WHEN** `g[Next(), Next()] += 10` over `{ { 1, 2, 3 }, { 4, 5, 6 } }`, `Next` answering 0 and then 1
- **THEN** `g[0, 1]` is 12, and `Next` ran twice

#### Scenario: An element handed by reference

- **WHEN** `int.TryParse("12", out g[0, 1])` and `Swap(ref g[0, 0], ref g[0, 1])`
- **THEN** each writes the element it names

#### Scenario: An element handed by reference, after what only reads

- **WHEN** `pen.Add(ref g[i++, 0])` over a variable `pen`, and `pen.AddOf(by, ref g[i + 1, 0])` over a variable `by`
- **THEN** each writes the element its indexes named before the call, and `i` stepped once

#### Scenario: An element handed by reference out of its turn

- **WHEN** `Take(i, ref g[0, i--])` or `Take(Next(), ref g[0, i])`
- **THEN** the build fails with EQ1004, since the element is taken before the call, and what is written before it reads what
  its index steps, or runs code

#### Scenario: A column past its row

- **WHEN** `g[0, 3]` of a `new int[2, 3]`
- **THEN** it throws `IndexOutOfRangeException`, where a flat position alone would answer the next row's first element

### Requirement: A type test of an array is refused

A type test of an array type, of any rank, by `is`, `as` or a pattern, SHALL fail the build with EQ2004 naming the type:
the browser's array says nothing of its elements' type.

#### Scenario: A test for an array

- **WHEN** a component writes `o is int[,]`, `o is int[]` or `o as int[,]` of an `object`
- **THEN** the build fails with EQ2004 naming the type and saying why no test can tell it, where the refusal named a package
