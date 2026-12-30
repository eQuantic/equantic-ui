## ADDED Requirements

### Requirement: A var pattern of several names takes the value apart

A pattern `var (a, b)` SHALL match and bind as `(var a, var b)` does, whatever takes the value apart: a tuple's items, a record's members, a
type's own `Deconstruct` or an extension's, called once, and an `object`'s items where it holds a tuple. A designation inside one SHALL be
taken apart the same way, and a discard SHALL bind nothing. It SHALL NOT match a null.

#### Scenario: A tuple that holds a function

- **WHEN** `(Func<int, int> F, int N) t = (n => n + 4, 2); return t is var (f, k) ? f(k) : 0;` runs
- **THEN** it answers 6, as in .NET, where the browser threw

#### Scenario: A record in a switch

- **WHEN** `p switch { var (a, b) when a > 3 => b + a, var (_, b) => b, null => "null" }` runs over `P(4, "x")`, `P(1, "y")` and a null
- **THEN** it answers `x4`, `y` and `null`, as in .NET

### Requirement: A type named past an alias is the type it names

A type named past `global::` or an alias of the file's SHALL be read, called, written, tested and declared of as the type is with no alias,
whichever namespace holds it, the global one included. No annotation of a module SHALL hold the alias.

#### Scenario: A static of a type in no namespace

- **WHEN** `global::Kid.Count = 8; global::Kid.Count += 2; return global::Kid.Count;` runs
- **THEN** it answers 10, as in .NET, where the build failed with EQ1001

#### Scenario: A member typed past the alias

- **WHEN** a class declares `public global::Kid? Kid;` and `public List<global::Kid> All = new();`, in a module written with type annotations
- **THEN** the annotations say `Kid | null` and `Kid[]`, the module bundles, and each answers as in .NET, where `global::Kid` did not parse
