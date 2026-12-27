## ADDED Requirements

### Requirement: An instance of a generic type holds the zero of its type argument

A field and an automatic property of a generic class, struct or record that nobody gives a value SHALL start at the zero of
the type argument its closed type names, and code of the type, of a type derived from it and of an interface whose default it
takes, its constructor and its initializers included, SHALL answer that zero for `default` and for a slot of a new array. A
type derived from a closed one SHALL answer the one it closes its base with. A struct declared in a generic type SHALL start
its members at the zeros of that type's arguments too, and an array of no slots SHALL ask for none. Each closed type's statics of a static generic
class SHALL start at that closed type's. A value of a closed type SHALL go on being one of the generic type's: a type test, a
key of a dictionary or a set, a copy, a `with`, equality and a value rebuilt from the wire answer as they did. A generic type
whose code asks for no zero, and one closed over classes alone, SHALL be built as it was.

#### Scenario: A field nobody assigned

- **WHEN** `new Slot<int>().Held` is read over `class Slot<T> { public T Held; }`, and `new Slot<Cell>().Held.Value++` runs
  over a struct
- **THEN** the first is 0 and the second raises a cell of that slot's own, as in .NET, where the first was null and the second
  threw

#### Scenario: A class derived from a closed type

- **WHEN** `class IntRing : Ring<int>` is built, over `class Ring<T> { T[] _all = new T[2]; public T At(int i) => _all[i]; }`
- **THEN** `At(1)` is 0

#### Scenario: A struct declared in a generic type

- **WHEN** `default(Outer<T>.Small)` is asked for in a generic method called over `int`, over
  `class Outer<T> { public struct Small { public T Of; } }`
- **THEN** its `Of` is 0, as in .NET

#### Scenario: Two type arguments the browser holds alike

- **WHEN** a generic factory makes a `Slot<(int, int)>` and then a `Slot<KeyValuePair<int, int>>`
- **THEN** the first holds a tuple and the second a pair, whose `Key` is 0

#### Scenario: A record's parameter left out

- **WHEN** `new Noted<int>(1).Other` is read over `record Noted<T>(T Value, T Other = default)`
- **THEN** it is 0, as in .NET

#### Scenario: Two closed types' statics

- **WHEN** `Cache<int>.Get()` and `Cache<bool>.Get()` answer the `Last` nobody assigned of `static class Cache<T>`
- **THEN** they are 0 and false

#### Scenario: A closed type over a class

- **WHEN** `Cache<string>.Get()` answers the `Last` nobody assigned of the same class, and a static of `interface IKeeps<T>`
  is read as `IKeeps<string>.Last`
- **THEN** both are null, and neither throws

#### Scenario: A copy constructor that copies nothing

- **WHEN** `(new Dropped<int>(4) with { }).Value` is read over `record Dropped<T>(T Value)`, whose copy constructor assigns
  nothing
- **THEN** it is 0, as in .NET

#### Scenario: A value from the wire

- **WHEN** a Server Action answers a `Box<int>`, whose method answers `default(T)`
- **THEN** the method answers 0 in the browser
