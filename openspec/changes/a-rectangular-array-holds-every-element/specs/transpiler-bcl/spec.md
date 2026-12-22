# transpiler-bcl

## ADDED Requirements

### Requirement: A rectangular array's members answer as .NET's

`Length`, `Rank`, `GetLength`, `GetLowerBound` and `GetUpperBound` of a rectangular array SHALL answer as .NET's, and
`foreach`, LINQ and a spread SHALL walk its elements row after row, the last dimension fastest. `Array.Clear` of the
whole array SHALL leave each element its type's default. Two arrays SHALL be equal by reference. Every other static of
`Array` over one SHALL fail the build with EQ2004, and so SHALL `Array.Clear` of a value whose type is `Array` itself.

#### Scenario: Its lengths

- **WHEN** `new int[2, 3].Length` and `new int[2, 3].GetLength(1)`
- **THEN** they answer 6 and 3, where `Length` answered the rows

#### Scenario: A walk

- **WHEN** `foreach (var v in g)` over `{ { 1, 2, 3 }, { 4, 5, 6 } }`
- **THEN** it hands 1 to 6 in order, where it handed two rows

#### Scenario: A static with no form

- **WHEN** a component writes `Array.Copy(g, h, 2)` or `Array.Clear(g, 0, 1)` over rectangular arrays
- **THEN** the build fails with EQ2004 naming the call

#### Scenario: A value typed Array

- **WHEN** `Array a = g; Array.Clear(a);` over a rectangular `g`
- **THEN** the build fails with EQ2004 naming the call, where it threw in the browser
