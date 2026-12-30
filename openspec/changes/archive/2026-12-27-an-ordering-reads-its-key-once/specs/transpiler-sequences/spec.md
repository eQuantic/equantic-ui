# transpiler-sequences

## ADDED Requirements

### Requirement: An ordering reads each key once, in .NET's order

`OrderBy`, `OrderByDescending`, `ThenBy`, `ThenByDescending`, `Order` and `OrderDescending`, and a query's `orderby`, SHALL
read each key once an element, every element's first key before any element's second, when the ordering is walked, over
the source as it is then. The order SHALL be stable. `First` and `Last` of an ordering SHALL read only what .NET reads to
find them, `Count()` no key, and `Any()` no key where the source says how many it holds. What `Skip` and `Take` leave of an
ordering SHALL count and find its first as .NET does. `MinBy` and `MaxBy` SHALL read each key once, in the source's order.

#### Scenario: Two keys

- **WHEN** `new[] { 3, 1, 2 }.OrderBy(a).ThenBy(b)` is walked and each selector logs what it reads
- **THEN** the log is `a3 a1 a2 b3 b1 b2`

#### Scenario: The first of an ordering

- **WHEN** `First()` is asked of it
- **THEN** the log is `a3 b3 a1 b1 a2`: the second key of an element whose first is not the least is not read

### Requirement: A key orders as its type does, or by the comparer handed

The key of an ordering, of a `MinBy` and of a `MaxBy` SHALL compare by its type's order, the one `Max` and a sorted
collection take: text in the current culture, a decimal and a date by value, an enum by its members' values, a NaN before
every number, null first, a tuple by its items in turn, and a type of the app's by the `CompareTo` it wrote. A comparer
handed to the call SHALL be the one that compares, and null SHALL stand for the default. A key .NET cannot compare SHALL
throw once two different ones are compared, a list held as itself, as an `object` or as an interface included, and one
object beside itself or a null SHALL be answered, as .NET answers both before it asks either; a struct is boxed at each
comparison, and SHALL throw beside itself too. A key whose type has no faithful order in
the browser SHALL fail the build with EQ1004, and so SHALL a `MinBy` or a `MaxBy` over a type parameter that says neither
`class` nor `struct`, whose answer for no element the browser cannot tell. A key held as `object`, as an `Enum`, as an
interface or as a class with no order of its own SHALL compare by what its value shows it is, a tuple's items included: an
object SHALL be asked only where its class is an `IComparable`, an `IComparable<T>` alone or a method of that name being
none, and where the first of two is not one the second SHALL be asked and its answer turned round. A char held so, and an
enum's member inside a tuple held so, are texts in the browser and SHALL compare as such.

#### Scenario: Names

- **WHEN** `new[] { "b", "B", "a", "C" }.Order()` is joined
- **THEN** it is `a,b,B,C`, where by code unit it is `B,C,a,b`

#### Scenario: An enum

- **WHEN** rows are ordered by an enum declared `Low, High, Average`
- **THEN** `High` comes before `Average`

#### Scenario: One object at every row

- **WHEN** rows are ordered by a class with no order of its own, which each of them holds one instance of, and then by a number
- **THEN** they come in the order of the number, and nothing throws

#### Scenario: A comparer

- **WHEN** `new[] { 1, 2, 3 }.OrderBy(x => x, Comparer<int>.Create((a, b) => b - a))` is joined
- **THEN** it is `3,2,1`

### Requirement: An ordering is a value that ThenBy refines

An ordering held in a local, a field or a parameter SHALL keep the keys it was ordered by: a `ThenBy` of it SHALL refine
that ordering, and SHALL leave the one held as it was.

#### Scenario: One held in a local

- **WHEN** `var held = rows.OrderBy(r => r.N % 2);` over 1 to 4, and `held.ThenByDescending(r => r.N)` is walked
- **THEN** the rows are `4,2,3,1`, and `held` is still `2,4,1,3`
