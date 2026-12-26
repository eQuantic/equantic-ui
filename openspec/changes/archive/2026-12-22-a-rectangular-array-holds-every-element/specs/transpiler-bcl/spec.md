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

### Requirement: Array.Clear and Array.Resize answer as .NET's

`Array.Clear` over an array of one dimension SHALL leave it as long as it was and each element, or each of the range, its
type's default, a struct's each its own. A null array and a range outside the array SHALL be refused as .NET refuses them,
with nothing cleared. `Array.Resize` SHALL assign the variable, the field or the element it is handed another array of the
new size, with what fits of the one it held and the type's default for the rest, and SHALL leave the one it held as it was;
an array of that size already SHALL stay the variable's, and a null one SHALL be a new array. A field of a struct or an item
of a tuple SHALL be assigned in the place it is handed alone, so another variable that holds the same value keeps the
array it had. Over a type parameter's
array the default is the one `default(T)` is written as, null.

#### Scenario: A whole array cleared

- **WHEN** `Array.Clear(a)` runs over `{ 1, 2, 3 }`
- **THEN** `a` holds `0,0,0`, as in .NET; it held nothing

#### Scenario: A range past the end

- **WHEN** `Array.Clear(a, 1, 2)` runs over `{ 1, 2 }`
- **THEN** it throws `IndexOutOfRangeException` and `a` holds `1,2`, as in .NET

#### Scenario: An array another name holds

- **WHEN** `var b = a; Array.Resize(ref a, 3); a[0] = 9;` runs over `{ 1, 2 }`
- **THEN** `b` holds `1,2` and `a` holds `9,2,0`, as in .NET; both held `9,2` and a hole

#### Scenario: A field of a value another name holds

- **WHEN** `var b = pens[1]; Array.Resize(ref pens[1].Items, 3);` runs over structs whose `Items` is null
- **THEN** `pens[1].Items` has 3 elements and `b.Items` is null still, as in .NET
